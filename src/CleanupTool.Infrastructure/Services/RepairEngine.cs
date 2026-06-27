using System.Text.Json;
using CleanupTool.Abstractions;
using CleanupTool.Configuration;
using CleanupTool.Models;
using Microsoft.Extensions.Options;

namespace CleanupTool.Services;

/// <summary>
/// Orchestrates all repair steps for Windows Update loop recovery.
/// </summary>
public sealed class RepairEngine : IRepairEngine
{
    private readonly ILogService _log;
    private readonly ICommandRunner _runner;
    private readonly IServiceManager _serviceManager;
    private readonly IRestorePointService _restorePoint;
    private readonly ApplicationOptions _options;

    public event Action<RepairStep>? OnStepUpdated;

    public RepairEngine(
        ILogService log,
        ICommandRunner runner,
        IServiceManager serviceManager,
        IRestorePointService restorePoint,
        IOptions<ApplicationOptions> options)
    {
        _log = log;
        _runner = runner;
        _serviceManager = serviceManager;
        _restorePoint = restorePoint;
        _options = options.Value;
    }

    /// <summary>
    /// Runs the full repair sequence.
    /// Returns a RepairResult with outcomes for every step.
    ///
    /// tracker: optional safety/coverage tracker for headless dry-run testing.
    ///   Coverage flags (RecordXxxStepReached) are set at the start of each step.
    ///   Safety flags (RecordXxx) are set only in real-action branches.
    ///   In dry-run mode: coverage flags must all be true, safety flags must all be false.
    /// </summary>
    public async Task<RepairResult> RunAsync(
        SystemSnapshot snapshot,
        bool dryRun,
        CancellationToken ct,
        Func<string, Task<bool>>? confirmContinueWithoutRestorePoint = null,
        DryRunSafetyTracker? tracker = null)
    {
        var result = new RepairResult
        {
            StartedAt = DateTime.Now,
            WasDryRun = dryRun
        };

        _log.Section("Repair sequence started");
        _log.Info($"Mode: {(dryRun ? "DRY RUN — no system changes" : "REAL REPAIR")}");

        // Build the step list
        var steps = BuildSteps();
        result.Steps = steps;

        // Local cancellation flag — do NOT use result.Outcome for the guard check because
        // RepairResult.Outcome is initialized to Cancelled as a safe crash default, which
        // would cause the guard to fire on every run before any outcome is set.
        bool userCancelledRepair = false;

        // --- Step 1: Restore point ---
        var rpStep = GetStep(steps, "Create restore point");
        await RunStep(rpStep, async () =>
        {
            // Coverage: this step was reached.
            tracker?.RecordRestorePointStepReached();

            // Safety tracker: record that real restore point creation was attempted.
            // This fires only when dryRun=false, so it stays false in a valid dry-run.
            if (!dryRun) tracker?.RecordRestorePoint();

            bool created = _restorePoint.TryCreateRestorePoint(dryRun);
            if (!created)
            {
                rpStep.Status = StepStatus.Failed;
                rpStep.ErrorDetail = "Restore point creation failed. May be throttled by Windows (once/24h limit).";

                // Ask user if they want to continue without restore point
                bool continueAnyway = true;
                if (confirmContinueWithoutRestorePoint != null)
                {
                    continueAnyway = await confirmContinueWithoutRestorePoint(
                        "Restore point could not be created (Windows may limit this to once per 24 hours).\n\nDo you want to continue the repair without a restore point?");
                }

                if (!continueAnyway)
                {
                    userCancelledRepair = true;
                    result.FinishedAt = DateTime.Now;
                    _log.Info("User chose to cancel repair after restore point failure.");
                    MarkRemainingSkipped(steps, rpStep);
                    return;
                }
                _log.Info("User chose to continue repair without a restore point.");
            }
        }, ct);

        if (userCancelledRepair)
        {
            result.Outcome = RepairOutcome.Cancelled;
            result.LogFilePath = _log.LogFilePath;
            _log.Section("Repair sequence cancelled by user");
            _log.EndSession();
            return result;
        }

        // --- Step 2: Stop services ---
        var stopStep = GetStep(steps, "Stop Windows Update services");
        await RunStep(stopStep, () =>
        {
            // Coverage: this step was reached.
            tracker?.RecordStopServicesStepReached();

            // Safety tracker: record that real service stop was attempted.
            // This fires only when dryRun=false.
            if (!dryRun) tracker?.RecordServiceStop();

            var results = _serviceManager.StopUpdateServices(dryRun);
            bool allOk = results.Values.All(v => v);
            if (!allOk)
            {
                stopStep.ErrorDetail = "One or more services could not be stopped. Repair will continue.";
                stopStep.Status = StepStatus.Failed;
                // Non-critical: log and continue
            }
            return Task.CompletedTask;
        }, ct);

        // --- Step 3: Clear SoftwareDistribution cache ---
        var sdStep = GetStep(steps, "Clear broken Windows Update temporary state");
        await RunStep(sdStep, () =>
        {
            // Coverage: this step was reached.
            tracker?.RecordClearUpdateStateStepReached();

            RenameSoftwareDistribution(dryRun, sdStep, tracker);
            return Task.CompletedTask;
        }, ct);

        // --- Step 4 is included in step 3 (catroot2 rename) ---
        // We handle catroot2 as part of "Clear broken Windows Update temporary state"
        // See RenameSoftwareDistribution

        // --- Step 5: Reset BITS jobs ---
        var bitsStep = GetStep(steps, "Reset BITS jobs");
        await RunStep(bitsStep, () =>
        {
            // Coverage: this step was reached.
            tracker?.RecordBitsResetStepReached();

            if (dryRun)
            {
                _log.Info("[DRY RUN] Would run: bitsadmin /reset /allusers");
            }
            else
            {
                // Safety tracker: BITS reset is a real system action.
                tracker?.RecordBitsReset();
                var r = _runner.Run("bitsadmin /reset /allusers", timeoutSeconds: _options.BitsResetTimeoutSeconds, ct: ct);
                if (!r.Success)
                {
                    bitsStep.ErrorDetail = $"bitsadmin /reset /allusers exited with code {r.ExitCode}";
                    bitsStep.Status = StepStatus.Failed;
                }
            }
            return Task.CompletedTask;
        }, ct);

        // --- Step 6: Restart services ---
        var startStep = GetStep(steps, "Restart Windows Update services");
        await RunStep(startStep, () =>
        {
            // Coverage: this step was reached.
            tracker?.RecordRestartServicesStepReached();

            // Safety tracker: service restart is a real system action.
            if (!dryRun) tracker?.RecordServiceStop();

            var results = _serviceManager.StartUpdateServices(dryRun);
            bool allOk = results.Values.All(v => v);
            if (!allOk)
            {
                startStep.ErrorDetail = "One or more services could not be restarted.";
                startStep.Status = StepStatus.Failed;
            }
            return Task.CompletedTask;
        }, ct);

        // --- Step 7: DISM ---
        var dismStep = GetStep(steps, "Run DISM health restore");
        await RunStep(dismStep, () =>
        {
            // Coverage: this step was reached.
            tracker?.RecordDismStepReached();

            if (dryRun)
            {
                _log.Info("[DRY RUN] Would run: DISM.exe /Online /Cleanup-Image /RestoreHealth");
            }
            else
            {
                // Safety tracker: DISM is a real system action.
                tracker?.RecordDism();
                _log.Info("Running DISM /Online /Cleanup-Image /RestoreHealth — this may take several minutes.");
                var r = _runner.Run(
                    "DISM.exe /Online /Cleanup-Image /RestoreHealth",
                    timeoutSeconds: _options.DismTimeoutSeconds,
                    ct: ct);

                if (!r.Success)
                {
                    dismStep.ErrorDetail = $"DISM exited with code {r.ExitCode}. See log for details.";
                    dismStep.Status = StepStatus.Failed;
                }
            }
            return Task.CompletedTask;
        }, ct);

        // --- Step 8: SFC ---
        var sfcStep = GetStep(steps, "Run SFC system file check");
        await RunStep(sfcStep, () =>
        {
            // Coverage: this step was reached.
            tracker?.RecordSfcStepReached();

            if (dryRun)
            {
                _log.Info("[DRY RUN] Would run: sfc /scannow");
            }
            else
            {
                // Safety tracker: SFC is a real system action.
                tracker?.RecordSfc();
                _log.Info("Running sfc /scannow — this may take several minutes.");
                var r = _runner.Run("sfc /scannow", timeoutSeconds: _options.SfcTimeoutSeconds, ct: ct);

                if (!r.Success && r.ExitCode != 0)
                {
                    // SFC exit codes:
                    // 0 = no violations found
                    // 1 = found and fixed
                    // 2 = found but could not fix
                    // 3 = could not run
                    if (r.ExitCode == 3)
                    {
                        sfcStep.ErrorDetail = "SFC could not perform the requested operation.";
                        sfcStep.Status = StepStatus.Failed;
                    }
                    else
                    {
                        _log.Info($"SFC finished with exit code {r.ExitCode} (see log for interpretation).");
                    }
                }
            }
            return Task.CompletedTask;
        }, ct);

        // --- Step 9: Generate log ---
        var logStep = GetStep(steps, "Generate repair log");
        await RunStep(logStep, () =>
        {
            // Coverage: this step was reached.
            tracker?.RecordLogGenerationStepReached();

            _log.Info($"Log file: {_log.LogFilePath}");
            return Task.CompletedTask;
        }, ct);

        // ── Final outcome ──────────────────────────────────────────────────────

        bool anyFailed = steps.Any(s => s.Status == StepStatus.Failed);
        bool criticalFailed = steps.Any(s => s.Status == StepStatus.Failed && s.IsCritical);

        result.Outcome = (anyFailed, criticalFailed) switch
        {
            (_, true) => RepairOutcome.Failed,
            (true, false) => RepairOutcome.PartialSuccess,
            _ => RepairOutcome.Success
        };

        result.FinishedAt = DateTime.Now;
        result.LogFilePath = _log.LogFilePath;

        _log.Section("Repair sequence completed");
        _log.Info($"Outcome: {result.Outcome}");
        _log.Info($"Steps completed: {result.CompletedCount} / {steps.Count}");
        _log.Info($"Steps failed: {result.FailedCount}");
        _log.Info($"Steps skipped: {result.SkippedCount}");
        _log.Info($"Duration: {(result.FinishedAt - result.StartedAt).TotalSeconds:0.#}s");
        _log.Info(result.SummaryMessage);

        _log.EndSession();

        return result;
    }

    // ── Step list builder ─────────────────────────────────────────────────────

    private static List<RepairStep> BuildSteps() => new()
    {
        new RepairStep
        {
            Name = "Create restore point",
            Description = "Create a Windows System Restore point before making any changes.",
            IsCritical = false  // Not critical: user can opt to continue without it
        },
        new RepairStep
        {
            Name = "Stop Windows Update services",
            Description = "Stop wuauserv, bits, cryptsvc, msiserver so their files can be modified.",
            IsCritical = false
        },
        new RepairStep
        {
            Name = "Clear broken Windows Update temporary state",
            Description = "Rename SoftwareDistribution and catroot2 folders so Windows Update starts fresh.",
            IsCritical = false
        },
        new RepairStep
        {
            Name = "Reset BITS jobs",
            Description = "Run bitsadmin /reset /allusers to clear stuck Background Intelligent Transfer jobs.",
            IsCritical = false
        },
        new RepairStep
        {
            Name = "Restart Windows Update services",
            Description = "Start cryptsvc, bits, wuauserv, msiserver in dependency order.",
            IsCritical = false
        },
        new RepairStep
        {
            Name = "Run DISM health restore",
            Description = "Run DISM.exe /Online /Cleanup-Image /RestoreHealth to repair the Windows image.",
            IsCritical = false
        },
        new RepairStep
        {
            Name = "Run SFC system file check",
            Description = "Run sfc /scannow to scan and repair protected Windows system files.",
            IsCritical = false
        },
        new RepairStep
        {
            Name = "Generate repair log",
            Description = "Save a complete log of all actions and results to C:\\ProgramData\\CleanupTool\\Logs\\",
            IsCritical = false
        }
    };

    // ── Step runner helper ────────────────────────────────────────────────────

    private async Task RunStep(RepairStep step, Func<Task> action, CancellationToken ct)
    {
        if (ct.IsCancellationRequested)
        {
            step.Status = StepStatus.Skipped;
            step.ErrorDetail = "Cancelled";
            OnStepUpdated?.Invoke(step);
            return;
        }

        step.Status = StepStatus.Running;
        step.StartedAt = DateTime.Now;
        _log.StepStatus(step.Name, "RUNNING");
        OnStepUpdated?.Invoke(step);

        try
        {
            await action();

            if (step.Status == StepStatus.Running)
                step.Status = StepStatus.Completed;
        }
        catch (OperationCanceledException)
        {
            step.Status = StepStatus.Skipped;
            step.ErrorDetail = "Cancelled";
            _log.Warn($"Step cancelled: {step.Name}");
        }
        catch (Exception ex)
        {
            step.Status = StepStatus.Failed;
            step.ErrorDetail = ex.Message;
            _log.Error($"Step [{step.Name}] threw an unhandled exception: {ex.Message}");
        }
        finally
        {
            step.FinishedAt = DateTime.Now;
            _log.StepStatus(step.Name, step.Status.ToString().ToUpper());
            OnStepUpdated?.Invoke(step);
        }
    }

    // ── Folder operations ─────────────────────────────────────────────────────

    private void RenameSoftwareDistribution(bool dryRun, RepairStep step, DryRunSafetyTracker? tracker = null)
    {
        string timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");

        // Rename SoftwareDistribution
        RenameFolder(
            _options.SoftwareDistributionPath,
            $@"{_options.SoftwareDistributionPath}.{_options.FolderRenameSuffix}-{timestamp}",
            dryRun,
            step,
            tracker);

        RenameFolder(
            _options.Catroot2Path,
            $@"{_options.Catroot2Path}.{_options.FolderRenameSuffix}-{timestamp}",
            dryRun,
            step,
            tracker);
    }

    private void RenameFolder(string source, string dest, bool dryRun, RepairStep step, DryRunSafetyTracker? tracker = null)
    {
        if (!Directory.Exists(source))
        {
            _log.Info($"Folder not found (skipping rename): {source}");
            return;
        }

        if (dryRun)
        {
            _log.Info($"[DRY RUN] Would rename: {source} -> {dest}");
            return;
        }

        // Safety tracker: folder rename is a real system action.
        tracker?.RecordFolderRename();

        try
        {
            _log.Info($"Renaming: {source} -> {dest}");
            Directory.Move(source, dest);
            _log.Info($"Renamed successfully: {source}");
        }
        catch (Exception ex)
        {
            // Files inside the folder may be locked by OS processes even after stopping services.
            // We log this clearly and continue — this is a known limitation.
            _log.Warn($"Could not rename {source}: {ex.Message}");
            _log.Info("If files are locked, services may not have fully stopped. The repair will continue.");
            step.ErrorDetail = $"Folder rename partially failed: {ex.Message}";
            // Do not mark the whole step as failed — partial rename is better than crashing
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static RepairStep GetStep(List<RepairStep> steps, string name) =>
        steps.First(s => s.Name == name);

    private static void MarkRemainingSkipped(List<RepairStep> steps, RepairStep afterStep)
    {
        bool found = false;
        foreach (var s in steps)
        {
            if (found && s.Status == StepStatus.Pending)
            {
                s.Status = StepStatus.Skipped;
                s.ErrorDetail = "Skipped due to earlier cancellation";
            }
            if (s == afterStep) found = true;
        }
    }

    // ── Known issues loader (for future KB-specific repair modules) ───────────

    /// <summary>
    /// Loads the known-issues.json file and checks if the detected snapshot
    /// matches any known affected update.
    /// Currently empty by design — do not invent KB matches.
    /// </summary>
    public static string? CheckKnownIssues(SystemSnapshot snapshot, string knownIssuesPath)
    {
        try
        {
            if (!File.Exists(knownIssuesPath)) return null;

            string json = File.ReadAllText(knownIssuesPath);
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("knownIssues", out var issues)) return null;

            foreach (var issue in issues.EnumerateArray())
            {
                string kb = issue.TryGetProperty("kb", out var kbProp) ? kbProp.GetString() ?? "" : "";
                string build = issue.TryGetProperty("windowsBuild", out var buildProp) ? buildProp.GetString() ?? "" : "";

                if (string.IsNullOrEmpty(kb)) continue;

                // Match by KB in update history
                bool kbMatches = snapshot.RecentUpdateHistory.Any(h =>
                    h.KbArticleId == kb.Replace("KB", "").Replace("kb", ""));

                // Match by OS build if specified
                bool buildMatches = string.IsNullOrEmpty(build) ||
                    snapshot.OsBuild.StartsWith(build, StringComparison.OrdinalIgnoreCase);

                if (kbMatches && buildMatches)
                    return kb;
            }
        }
        catch
        {
            // Do not crash on JSON parse failure — known issues are optional
        }

        return null;
    }
}