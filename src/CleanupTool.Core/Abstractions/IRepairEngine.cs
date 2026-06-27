using CleanupTool.Models;

namespace CleanupTool.Abstractions;

/// <summary>Orchestrates the Windows Update repair sequence.</summary>
public interface IRepairEngine
{
    event Action<RepairStep>? OnStepUpdated;

    Task<RepairResult> RunAsync(
        SystemSnapshot snapshot,
        bool dryRun,
        CancellationToken ct,
        Func<string, Task<bool>>? confirmContinueWithoutRestorePoint = null,
        DryRunSafetyTracker? tracker = null);
}
