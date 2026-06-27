using System.Text.Json.Serialization;

namespace CleanupTool.Models;

/// <summary>
/// Machine-readable JSON result of a VM real-mode repair test.
/// Written to: C:\ProgramData\CleanupTool\TestResults\vm-real-result-[timestamp].json
///
/// IMPORTANT: This mode runs the REAL repair engine.
/// It must only be run inside a Windows VM with a snapshot taken beforehand.
///
/// Two safety guards are required before repair begins:
///   1. The --confirm-vm-snapshot command-line flag
///   2. The file C:\ProgramData\CleanupTool\VM_TEST_CONFIRMED.txt must exist
///
/// If either guard is missing, the runner aborts immediately without any repair.
/// </summary>
public class VmRealTestResult
{
    // ── Run metadata ──────────────────────────────────────────────────────────

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    [JsonPropertyName("appVersion")]
    public string AppVersion { get; set; } = string.Empty;

    [JsonPropertyName("windowsVersion")]
    public string WindowsVersion { get; set; } = string.Empty;

    [JsonPropertyName("osBuild")]
    public string OsBuild { get; set; } = string.Empty;

    [JsonPropertyName("architecture")]
    public string Architecture { get; set; } = string.Empty;

    [JsonPropertyName("isAdmin")]
    public bool IsAdmin { get; set; }

    // ── Safety guards ─────────────────────────────────────────────────────────

    [JsonPropertyName("vmSnapshotConfirmed")]
    public bool VmSnapshotConfirmed { get; set; }

    [JsonPropertyName("confirmationFilePresent")]
    public bool ConfirmationFilePresent { get; set; }

    // ── Repair phase tracking ─────────────────────────────────────────────────

    [JsonPropertyName("scanCompleted")]
    public bool ScanCompleted { get; set; }

    [JsonPropertyName("repairStarted")]
    public bool RepairStarted { get; set; }

    [JsonPropertyName("restorePointAttempted")]
    public bool RestorePointAttempted { get; set; }

    [JsonPropertyName("servicesStopAttempted")]
    public bool ServicesStopAttempted { get; set; }

    [JsonPropertyName("updateFoldersRenameAttempted")]
    public bool UpdateFoldersRenameAttempted { get; set; }

    [JsonPropertyName("bitsResetAttempted")]
    public bool BitsResetAttempted { get; set; }

    [JsonPropertyName("servicesRestartAttempted")]
    public bool ServicesRestartAttempted { get; set; }

    [JsonPropertyName("dismAttempted")]
    public bool DismAttempted { get; set; }

    [JsonPropertyName("sfcAttempted")]
    public bool SfcAttempted { get; set; }

    [JsonPropertyName("logGenerated")]
    public bool LogGenerated { get; set; }

    // ── Before/after state snapshots ──────────────────────────────────────────

    [JsonPropertyName("beforeSnapshot")]
    public VmTestSnapshot BeforeSnapshot { get; set; } = new();

    [JsonPropertyName("afterSnapshot")]
    public VmTestSnapshot AfterSnapshot { get; set; } = new();

    // ── Log file ──────────────────────────────────────────────────────────────

    [JsonPropertyName("logFilePath")]
    public string LogFilePath { get; set; } = string.Empty;

    [JsonPropertyName("repairOutcome")]
    public string RepairOutcome { get; set; } = string.Empty;

    // ── Final verdict ─────────────────────────────────────────────────────────

    [JsonPropertyName("passed")]
    public bool Passed { get; set; }

    [JsonPropertyName("errors")]
    public List<string> Errors { get; set; } = new();

    // ── Pass evaluation ───────────────────────────────────────────────────────

    public void EvaluatePass()
    {
        // Safety guards must both be present
        if (!VmSnapshotConfirmed)
            Errors.Add("FAIL: VM snapshot was not confirmed (--confirm-vm-snapshot flag missing)");
        if (!ConfirmationFilePresent)
            Errors.Add("FAIL: VM_TEST_CONFIRMED.txt was not present");

        // Must be running as admin for real repair
        if (!IsAdmin)
            Errors.Add("FAIL: VM real-mode test must run as administrator");

        // Scan must complete
        if (!ScanCompleted)
            Errors.Add("FAIL: System scan did not complete");

        // Repair must start
        if (!RepairStarted)
            Errors.Add("FAIL: Repair engine did not start");

        // All repair steps must have been attempted
        if (!RestorePointAttempted)    Errors.Add("FAIL: Restore point step was not attempted");
        if (!ServicesStopAttempted)    Errors.Add("FAIL: Stop services step was not attempted");
        if (!UpdateFoldersRenameAttempted) Errors.Add("FAIL: Folder rename step was not attempted");
        if (!BitsResetAttempted)       Errors.Add("FAIL: BITS reset step was not attempted");
        if (!ServicesRestartAttempted) Errors.Add("FAIL: Restart services step was not attempted");
        if (!DismAttempted)            Errors.Add("FAIL: DISM step was not attempted");
        if (!SfcAttempted)             Errors.Add("FAIL: SFC step was not attempted");
        if (!LogGenerated)             Errors.Add("FAIL: Log file was not generated");

        // Log file must exist
        if (string.IsNullOrEmpty(LogFilePath))
            Errors.Add("FAIL: logFilePath is empty");
        else if (!File.Exists(LogFilePath))
            Errors.Add($"FAIL: log file does not exist: {LogFilePath}");

        // Repair outcome must not be a hard failure
        if (RepairOutcome == "Failed")
            Errors.Add("FAIL: Repair outcome was Failed — review log for critical step failures");

        Passed = Errors.Count == 0;
    }
}

/// <summary>
/// Point-in-time system state snapshot captured before and after repair.
/// </summary>
public class VmTestSnapshot
{
    [JsonPropertyName("capturedAt")]
    public string CapturedAt { get; set; } = string.Empty;

    [JsonPropertyName("windowsVersion")]
    public string WindowsVersion { get; set; } = string.Empty;

    [JsonPropertyName("osBuild")]
    public string OsBuild { get; set; } = string.Empty;

    [JsonPropertyName("freeDiskSpaceGb")]
    public double FreeDiskSpaceGb { get; set; }

    [JsonPropertyName("pendingRebootKeyExists")]
    public bool PendingRebootKeyExists { get; set; }

    [JsonPropertyName("componentServicingRebootPending")]
    public bool ComponentServicingRebootPending { get; set; }

    [JsonPropertyName("wuauservStatus")]
    public string WuauservStatus { get; set; } = string.Empty;

    [JsonPropertyName("bitsStatus")]
    public string BitsStatus { get; set; } = string.Empty;

    [JsonPropertyName("cryptsvcStatus")]
    public string CryptSvcStatus { get; set; } = string.Empty;

    [JsonPropertyName("softwareDistributionExists")]
    public bool SoftwareDistributionExists { get; set; }

    [JsonPropertyName("catroot2Exists")]
    public bool Catroot2Exists { get; set; }

    // After-repair fields (only populated in AfterSnapshot)

    [JsonPropertyName("softwareDistributionBackupExists")]
    public bool SoftwareDistributionBackupExists { get; set; }

    [JsonPropertyName("catroot2BackupExists")]
    public bool Catroot2BackupExists { get; set; }

    [JsonPropertyName("dismExitCode")]
    public int? DismExitCode { get; set; }

    [JsonPropertyName("sfcExitCode")]
    public int? SfcExitCode { get; set; }
}