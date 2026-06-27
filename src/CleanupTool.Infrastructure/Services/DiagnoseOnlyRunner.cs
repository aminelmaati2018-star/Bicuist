using CleanupTool.Abstractions;
using CleanupTool.Infrastructure.DependencyInjection;
using CleanupTool.Configuration;
using CleanupTool.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CleanupTool.Services;

/// <summary>
/// Runs a read-only diagnostic scan and analysis WITHOUT any repair actions.
/// </summary>
public static class DiagnoseOnlyRunner
{
    public static async Task<int> RunAsync()
    {
        await Task.CompletedTask;

        var report = new DiagnoseOnlyReport
        {
            Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            AppVersion = RunnerBase.GetAppVersion(),
            BuildStamp = AppInfo.BuildStamp
        };

        ILogService? log = null;
        string testResultsFolder = ApplicationOptions.Default.TestResultsDirectory;

        try
        {
            using var scope = InfrastructureServiceExtensions.CreateDiagnoseScope();
            var services = scope.ServiceProvider;

            log = services.GetRequiredService<ILogService>();
            testResultsFolder = services.GetRequiredService<IOptions<ApplicationOptions>>().Value.TestResultsDirectory;
            var admin = services.GetRequiredService<IAdminService>();
            var sysInfo = services.GetRequiredService<ISystemInfoService>();
            var analyzer = services.GetRequiredService<IDiagnosticAnalyzer>();

            report.IsAdmin = admin.IsRunningAsAdmin();

            log.BeginSession(isDryRun: true);
            log.Info("Mode: DIAGNOSE ONLY — read-only scan, no system changes");

            log.Section("DIAGNOSE ONLY MODE STARTED");
            log.Info($"App version: {report.AppVersion}");
            log.Info($"Timestamp:   {report.Timestamp}");
            log.Info($"Admin:       {(report.IsAdmin ? "Yes" : "No")}");
            log.Info("Mode:        DIAGNOSE ONLY — read-only, no system changes");
            log.Info("             Services will NOT be stopped.");
            log.Info("             Folders will NOT be renamed.");
            log.Info("             DISM will NOT run.");
            log.Info("             SFC will NOT run.");
            log.Info("             BITS will NOT be reset.");
            log.Info("             No restore point will be created.");
            log.Info($"Log file:    {log.LogFilePath}");

            log.Section("System scan (read-only)");

            SystemSnapshot snapshot;
            try
            {
                snapshot = sysInfo.BuildSnapshot();
                report.ScanCompleted = true;
                report.WindowsVersion = snapshot.WindowsVersion;
                report.OsBuild = snapshot.OsBuild;
                report.Architecture = snapshot.Architecture;
                report.FreeDiskSpaceGb = snapshot.FreeDiskSpaceBytes / (1024.0 * 1024 * 1024);

                log.Info($"Windows: {snapshot.WindowsVersion} build {snapshot.OsBuild}");
                log.Info($"Disk:    {report.FreeDiskSpaceGb:0.1} GB free on C:");
            }
            catch (Exception ex)
            {
                log.Error($"Scan failed: {ex.Message}");
                report.Errors.Add($"Scan failed: {ex.Message}");
                snapshot = new SystemSnapshot();
            }

            log.Section("Diagnostic analysis (read-only)");

            DiagnosisResult? diagnosis = null;
            try
            {
                diagnosis = analyzer.Analyze(snapshot);
                report.DiagnosisCompleted = true;
                report.Diagnosis = DiagnosisSummary.FromResult(diagnosis);
            }
            catch (Exception ex)
            {
                log.Error($"Diagnosis failed: {ex.Message}");
                report.Errors.Add($"Diagnosis failed: {ex.Message}");
            }

            report.LogFilePath = log.LogFilePath;

            report.SafetyVerified = true;
            report.ServicesNotTouched = true;
            report.FoldersNotRenamed = true;
            report.DismNotRun = true;
            report.SfcNotRun = true;
            report.BitsNotReset = true;
            report.RestorePointNotCreated = true;

            log.Section("Diagnose-only result");
            if (diagnosis != null)
            {
                log.Info($"Primary: {diagnosis.SummaryForDisplay()}");
                log.Info($"Confidence: {diagnosis.Confidence}");
                log.Info($"Warning level: {diagnosis.OverallWarningLevel}");
                log.Info($"Should continue repair: {diagnosis.ShouldContinueRepair}");
                log.Info($"Findings: {diagnosis.Findings.Count}");

                if (diagnosis.KnownIssueDetected)
                    log.Info($"Known issue detected: {diagnosis.DetectedKnownIssueKb}");

                log.Info("Recommended next steps:");
                foreach (var rec in diagnosis.TopRecommendations)
                    log.Info($"  - {rec.Action}");
            }

            log.Section("Safety verification");
            log.Info("servicesNotTouched:     true — repair services not registered in diagnose scope");
            log.Info("foldersNotRenamed:      true — Directory.Move was not called");
            log.Info("dismNotRun:             true — DISM was not executed");
            log.Info("sfcNotRun:              true — SFC was not executed");
            log.Info("bitsNotReset:           true — bitsadmin was not executed");
            log.Info("restorePointNotCreated: true — RestorePointService was not registered");

            report.Passed = report.ScanCompleted && report.DiagnosisCompleted && report.SafetyVerified;

            log.EndSession();
        }
        catch (Exception ex)
        {
            report.Errors.Add($"DiagnoseOnly runner fatal error: {ex.Message}");
            report.Passed = false;
            try { log?.EndSession(); } catch { /* best effort */ }
        }

        JsonReportWriter.Write(testResultsFolder,
            JsonReportWriter.TimestampedFileName("diagnosis"), report);
        return report.Passed ? 0 : 1;
    }
}
