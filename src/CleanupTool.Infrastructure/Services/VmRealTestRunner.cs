using CleanupTool.Abstractions;
using CleanupTool.Infrastructure.DependencyInjection;
using CleanupTool.Configuration;
using CleanupTool.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Win32;
using System.ServiceProcess;

namespace CleanupTool.Services;

/// <summary>
/// Runs the REAL repair engine inside a controlled Windows VM for validation.
/// No WinForms UI is opened.
///
/// TWO SAFETY GUARDS are required before any repair begins:
///   Guard 1: --confirm-vm-snapshot must be present in command-line args.
///   Guard 2: C:\ProgramData\CleanupTool\VM_TEST_CONFIRMED.txt must exist on disk.
///
/// If EITHER guard is missing, the runner aborts immediately without touching the system.
///
/// IMPORTANT: This runner uses the REAL repair engine (dryRun = false).
/// It must only be run inside a Windows VM with a snapshot taken beforehand.
/// Never run this on a main PC.
///
/// Outputs:
///   - JSON result: C:\ProgramData\CleanupTool\TestResults\vm-real-result-[timestamp].json
///   - Log file:    C:\ProgramData\CleanupTool\Logs\cleanup-[timestamp].log
///
/// Exit codes:
///   0 = all steps attempted, repair completed (Success or PartialSuccess)
///   1 = guards failed, or repair could not run, or repair outcome was Failed
/// </summary>
public static class VmRealTestRunner
{
    public static async Task<int> RunAsync(bool vmSnapshotFlagPresent)
    {
        using var scope = InfrastructureServiceExtensions.CreateRepairScope();
        var services = scope.ServiceProvider;
        var options = services.GetRequiredService<IOptions<ApplicationOptions>>().Value;
        var admin = services.GetRequiredService<IAdminService>();

        var result = new VmRealTestResult
        {
            Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            AppVersion = RunnerBase.GetAppVersion(),
            IsAdmin = admin.IsRunningAsAdmin(),
            VmSnapshotConfirmed = vmSnapshotFlagPresent,
            ConfirmationFilePresent = File.Exists(options.VmTestConfirmationFile)
        };

        ILogService? log = null;

        try
        {
            // ── Guard 1: --confirm-vm-snapshot flag ───────────────────────────

            if (!vmSnapshotFlagPresent)
            {
                string msg = "VM real-mode test requires a Windows VM snapshot. " +
                             "This command must not be run on a main PC.\n\n" +
                             "Run: CleanupTool.exe --vm-real-test --confirm-vm-snapshot";
                Console.Error.WriteLine(msg);
                result.Errors.Add("Guard 1 failed: --confirm-vm-snapshot flag not present");
                result.Passed = false;
                WriteJsonReport(result, options.TestResultsDirectory);
                return 1;
            }

            // ── Guard 2: VM_TEST_CONFIRMED.txt ────────────────────────────────

            if (!File.Exists(options.VmTestConfirmationFile))
            {
                string msg = "VM test confirmation file missing.\n" +
                             $"Create this file only inside a Windows VM after taking a snapshot:\n" +
                             $"  {options.VmTestConfirmationFile}\n\n" +
                             "This guard prevents accidental real-mode execution on a main PC.";
                Console.Error.WriteLine(msg);
                result.Errors.Add($"Guard 2 failed: {options.VmTestConfirmationFile} does not exist");
                result.Passed = false;
                WriteJsonReport(result, options.TestResultsDirectory);
                return 1;
            }

            // ── Guard 3: Administrator required ───────────────────────────────

            if (!result.IsAdmin)
            {
                string msg = "VM real-mode test must run as Administrator.\n" +
                             "Open PowerShell as Administrator and run again.";
                Console.Error.WriteLine(msg);
                result.Errors.Add("Guard 3 failed: not running as administrator");
                result.Passed = false;
                WriteJsonReport(result, options.TestResultsDirectory);
                return 1;
            }

            // ── All guards passed — proceed with setup ────────────────────────

            log = services.GetRequiredService<ILogService>();
            log.BeginSession(isDryRun: false);

            var sysInfo = services.GetRequiredService<ISystemInfoService>();
            var engine = services.GetRequiredService<IRepairEngine>();

            log.Section("VM REAL-MODE TEST STARTED");
            log.Info($"App version:       {result.AppVersion}");
            log.Info($"Timestamp:         {result.Timestamp}");
            log.Info("Mode:              REAL REPAIR — this is not a dry-run");
            log.Info($"Confirmation file: {options.VmTestConfirmationFile} (present)");
            log.Info($"Admin status:      Running as administrator");
            log.Info($"Log file:          {log.LogFilePath}");
            log.Info("WARNING: Real system changes will be made.");

            // ── System scan ───────────────────────────────────────────────────

            log.Section("System scan");

            SystemSnapshot snapshot;
            try
            {
                snapshot = sysInfo.BuildSnapshot();
                result.ScanCompleted   = true;
                result.WindowsVersion  = snapshot.WindowsVersion;
                result.OsBuild         = snapshot.OsBuild;
                result.Architecture    = snapshot.Architecture;

                log.Info($"Windows version: {snapshot.WindowsVersion}");
                log.Info($"OS build:        {snapshot.OsBuild}");
                log.Info($"Architecture:    {snapshot.Architecture}");
            }
            catch (Exception ex)
            {
                result.ScanCompleted = false;
                result.Errors.Add($"Scan failed: {ex.Message}");
                log.Error($"Scan exception: {ex.Message}");
                snapshot = new SystemSnapshot();
            }

            // ── Before snapshot ───────────────────────────────────────────────

            log.Section("Capturing before-repair system state");
            result.BeforeSnapshot = CaptureSnapshot(log);
            log.Info($"Before: wuauserv={result.BeforeSnapshot.WuauservStatus}");
            log.Info($"Before: SoftwareDistribution exists={result.BeforeSnapshot.SoftwareDistributionExists}");
            log.Info($"Before: catroot2 exists={result.BeforeSnapshot.Catroot2Exists}");
            log.Info($"Before: PendingReboot={result.BeforeSnapshot.PendingRebootKeyExists}");

            // ── Real repair engine ────────────────────────────────────────────

            log.Section("Real repair engine");

            var tracker = new DryRunSafetyTracker();
            result.RepairStarted = true;

            RepairResult repairResult;
            try
            {
                // In VM real mode, always continue past restore point failure
                // (user said to proceed; restore point failure is already logged)
                repairResult = await engine.RunAsync(
                    snapshot,
                    dryRun: false,
                    ct: CancellationToken.None,
                    confirmContinueWithoutRestorePoint: _ => Task.FromResult(true),
                    tracker: tracker);

                result.RepairOutcome = repairResult.Outcome.ToString();
                log.Info($"Repair engine completed. Outcome: {repairResult.Outcome}");
            }
            catch (Exception ex)
            {
                result.RepairStarted = false;
                result.Errors.Add($"Repair engine exception: {ex.Message}");
                log.Error($"Repair engine threw exception: {ex.Message}");
                repairResult = new RepairResult { Outcome = RepairOutcome.Failed };
                result.RepairOutcome = "Failed";
            }

            // ── Map tracker → VM result fields ────────────────────────────────
            // In real mode, safety flags indicate what was ACTUALLY attempted.
            // All should be true if the repair ran normally.

            result.RestorePointAttempted       = tracker.AttemptedRestorePoint;
            result.ServicesStopAttempted        = tracker.AttemptedServiceStop;
            result.UpdateFoldersRenameAttempted = tracker.AttemptedFolderRename;
            result.BitsResetAttempted           = tracker.AttemptedBitsReset;
            result.ServicesRestartAttempted     = tracker.AttemptedServiceStop; // reused flag covers both stop+restart
            result.DismAttempted                = tracker.AttemptedDism;
            result.SfcAttempted                 = tracker.AttemptedSfc;
            result.LogGenerated                 = tracker.LogGenerationStepReached;

            // ── After snapshot ────────────────────────────────────────────────

            log.Section("Capturing after-repair system state");
            result.AfterSnapshot = CaptureSnapshot(log);

            // Check for renamed backup folders
            result.AfterSnapshot.SoftwareDistributionBackupExists =
                Directory.EnumerateDirectories(Path.GetDirectoryName(options.SoftwareDistributionPath)!,
                    $"{Path.GetFileName(options.SoftwareDistributionPath)}.{options.FolderRenameSuffix}-*").Any();
            result.AfterSnapshot.Catroot2BackupExists =
                Directory.EnumerateDirectories(Path.GetDirectoryName(options.Catroot2Path)!,
                    $"{Path.GetFileName(options.Catroot2Path)}.{options.FolderRenameSuffix}-*").Any();

            log.Info($"After: wuauserv={result.AfterSnapshot.WuauservStatus}");
            log.Info($"After: SoftwareDistribution exists={result.AfterSnapshot.SoftwareDistributionExists}");
            log.Info($"After: SoftwareDistribution backup exists={result.AfterSnapshot.SoftwareDistributionBackupExists}");
            log.Info($"After: catroot2 backup exists={result.AfterSnapshot.Catroot2BackupExists}");

            // ── Log file path ─────────────────────────────────────────────────

            result.LogFilePath = log.LogFilePath;

            // ── Evaluate pass/fail ────────────────────────────────────────────

            result.EvaluatePass();

            log.Section("VM REAL-MODE TEST RESULT");
            log.Info($"passed:         {result.Passed}");
            log.Info($"repairOutcome:  {result.RepairOutcome}");
            log.Info($"logFilePath:    {result.LogFilePath}");

            if (result.Errors.Count > 0)
            {
                log.Error("Errors:");
                foreach (var e in result.Errors)
                    log.Error($"  {e}");
            }

            log.EndSession();
        }
        catch (Exception ex)
        {
            result.Errors.Add($"VM test runner fatal error: {ex.Message}");
            result.Passed = false;
            try { log?.EndSession(); } catch { /* best effort */ }
        }

        JsonReportWriter.Write(options.TestResultsDirectory,
            JsonReportWriter.TimestampedFileName("vm-real-result"), result);
        return result.Passed ? 0 : 1;
    }

    // ── Before/after system state snapshot ───────────────────────────────────

    private static VmTestSnapshot CaptureSnapshot(ILogService log)
    {
        var snap = new VmTestSnapshot
        {
            CapturedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };

        // OS version
        try
        {
            snap.WindowsVersion = Environment.OSVersion.VersionString;
            snap.OsBuild = Environment.OSVersion.Version.Build.ToString();
        }
        catch (Exception ex) { log.Warn($"Snapshot: OS version read failed: {ex.Message}"); }

        // Free disk space on C:
        try
        {
            var drive = new DriveInfo("C");
            snap.FreeDiskSpaceGb = Math.Round(drive.AvailableFreeSpace / (1024.0 * 1024 * 1024), 1);
        }
        catch (Exception ex) { log.Warn($"Snapshot: Disk space read failed: {ex.Message}"); }

        // Pending reboot registry keys
        snap.PendingRebootKeyExists = RegistryKeyExists(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
        snap.ComponentServicingRebootPending = RegistryKeyExists(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending");

        // Service statuses
        snap.WuauservStatus  = GetServiceStatus("wuauserv");
        snap.BitsStatus      = GetServiceStatus("bits");
        snap.CryptSvcStatus  = GetServiceStatus("cryptsvc");

        // Folder existence
        snap.SoftwareDistributionExists = Directory.Exists(ApplicationOptions.Default.SoftwareDistributionPath);
        snap.Catroot2Exists             = Directory.Exists(ApplicationOptions.Default.Catroot2Path);

        return snap;
    }

    private static bool RegistryKeyExists(string subKeyPath)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(subKeyPath);
            return key != null;
        }
        catch { return false; }
    }

    private static string GetServiceStatus(string serviceName)
    {
        try
        {
            using var sc = new System.ServiceProcess.ServiceController(serviceName);
            return sc.Status.ToString();
        }
        catch { return "Unknown"; }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static void WriteJsonReport(VmRealTestResult result, string folder) =>
        JsonReportWriter.Write(folder, JsonReportWriter.TimestampedFileName("vm-real-result"), result);
}