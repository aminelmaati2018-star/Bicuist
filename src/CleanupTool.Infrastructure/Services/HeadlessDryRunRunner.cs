using CleanupTool.Abstractions;
using CleanupTool.Infrastructure.DependencyInjection;
using CleanupTool.Configuration;
using CleanupTool.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CleanupTool.Services;

/// <summary>
/// Runs the full scan and repair engine in headless dry-run mode.
/// </summary>
public static class HeadlessDryRunRunner
{
    public static async Task<int> RunAsync()
    {
        var result = new HeadlessDryRunResult
        {
            Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            AppVersion = RunnerBase.GetAppVersion()
        };

        ILogService? log = null;
        string testResultsFolder = ApplicationOptions.Default.TestResultsDirectory;

        try
        {
            using var scope = InfrastructureServiceExtensions.CreateRepairScope();
            var services = scope.ServiceProvider;

            log = services.GetRequiredService<ILogService>();
            testResultsFolder = services.GetRequiredService<IOptions<ApplicationOptions>>().Value.TestResultsDirectory;
            var admin = services.GetRequiredService<IAdminService>();
            var sysInfo = services.GetRequiredService<ISystemInfoService>();
            var engine = services.GetRequiredService<IRepairEngine>();

            log.BeginSession(isDryRun: true);

            log.Section("HEADLESS DRY-RUN TEST STARTED");
            log.Info($"App version:  {result.AppVersion}");
            log.Info($"Timestamp:    {result.Timestamp}");
            log.Info("Mode:         DRY RUN — no system changes will be made");
            log.Info($"Test results: {testResultsFolder}");
            log.Info($"Log file:     {log.LogFilePath}");

            result.IsAdmin = admin.IsRunningAsAdmin();
            log.Info($"Admin status: {(result.IsAdmin ? "Running as administrator" : "Not running as administrator")}");

            log.Section("System scan");

            SystemSnapshot snapshot;
            try
            {
                snapshot = sysInfo.BuildSnapshot();
                result.ScanCompleted = true;
                result.WindowsVersion = snapshot.WindowsVersion;
                result.OsBuild = snapshot.OsBuild;
                result.Architecture = snapshot.Architecture;

                log.Info($"Windows version: {snapshot.WindowsVersion}");
                log.Info($"OS build:        {snapshot.OsBuild}");
                log.Info($"Architecture:    {snapshot.Architecture}");
                log.Info("Scan completed:  true");
            }
            catch (Exception ex)
            {
                result.ScanCompleted = false;
                result.Errors.Add($"Scan failed: {ex.Message}");
                log.Error($"Scan threw an exception: {ex.Message}");
                snapshot = new SystemSnapshot();
            }

            log.Section("Repair engine (dry-run)");

            var tracker = new DryRunSafetyTracker();

            try
            {
                var repairResult = await engine.RunAsync(
                    snapshot,
                    dryRun: true,
                    ct: CancellationToken.None,
                    confirmContinueWithoutRestorePoint: _ => Task.FromResult(true),
                    tracker: tracker);

                result.RepairEngineRan = true;
                result.RepairOutcome = repairResult.Outcome.ToString();
                log.Info($"Repair engine completed. Outcome: {repairResult.Outcome}");
            }
            catch (Exception ex)
            {
                result.RepairEngineRan = false;
                result.Errors.Add($"Repair engine threw an exception: {ex.Message}");
                log.Error($"Repair engine exception: {ex.Message}");
            }

            result.RestorePointStepReached = tracker.RestorePointStepReached;
            result.StopServicesStepReached = tracker.StopServicesStepReached;
            result.ClearUpdateStateStepReached = tracker.ClearUpdateStateStepReached;
            result.BitsResetStepReached = tracker.BitsResetStepReached;
            result.RestartServicesStepReached = tracker.RestartServicesStepReached;
            result.DismStepReached = tracker.DismStepReached;
            result.SfcStepReached = tracker.SfcStepReached;
            result.LogGenerationStepReached = tracker.LogGenerationStepReached;

            result.ServicesStopped = tracker.AttemptedServiceStop;
            result.FoldersRenamed = tracker.AttemptedFolderRename;
            result.RestorePointCreated = tracker.AttemptedRestorePoint;
            result.DismExecuted = tracker.AttemptedDism;
            result.SfcExecuted = tracker.AttemptedSfc;
            result.BitsResetExecuted = tracker.AttemptedBitsReset;
            result.RealSystemChanges = tracker.AttemptedRealSystemChange;

            result.LogFilePath = log.LogFilePath;

            foreach (var violation in tracker.GetViolations())
            {
                result.Errors.Add(violation);
                log.Error(violation);
            }

            foreach (var missing in tracker.GetMissingSteps())
            {
                result.Errors.Add(missing);
                log.Error(missing);
            }

            result.EvaluatePass();

            log.Section("HEADLESS DRY-RUN TEST RESULT");
            log.Info($"passed:                       {result.Passed}");
            log.Info("-- Simulation coverage (must all be true) --");
            log.Info($"restorePointStepReached:      {result.RestorePointStepReached}");
            log.Info($"stopServicesStepReached:      {result.StopServicesStepReached}");
            log.Info($"clearUpdateStateStepReached:  {result.ClearUpdateStateStepReached}");
            log.Info($"bitsResetStepReached:         {result.BitsResetStepReached}");
            log.Info($"restartServicesStepReached:   {result.RestartServicesStepReached}");
            log.Info($"dismStepReached:              {result.DismStepReached}");
            log.Info($"sfcStepReached:               {result.SfcStepReached}");
            log.Info($"logGenerationStepReached:     {result.LogGenerationStepReached}");
            log.Info("-- Real-action safety (must all be false) --");
            log.Info($"servicesStopped:              {result.ServicesStopped}");
            log.Info($"foldersRenamed:               {result.FoldersRenamed}");
            log.Info($"restorePointCreated:          {result.RestorePointCreated}");
            log.Info($"dismExecuted:                 {result.DismExecuted}");
            log.Info($"sfcExecuted:                  {result.SfcExecuted}");
            log.Info($"bitsResetExecuted:            {result.BitsResetExecuted}");
            log.Info($"realSystemChanges:            {result.RealSystemChanges}");
            log.Info($"logFilePath:                  {result.LogFilePath}");
            log.Info($"logFileExists:                {result.LogFileExists}");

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
            result.Errors.Add($"Headless runner fatal error: {ex.Message}");
            result.Passed = false;
            try { log?.EndSession(); } catch { /* best effort */ }
        }

        JsonReportWriter.Write(testResultsFolder,
            JsonReportWriter.TimestampedFileName("dry-run-result"), result);
        return result.Passed ? 0 : 1;
    }
}
