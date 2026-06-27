namespace CleanupTool.Models;

/// <summary>
/// Overall outcome category of a completed repair run.
/// </summary>
public enum RepairOutcome
{
    /// <summary>All important steps completed successfully.</summary>
    Success,

    /// <summary>Completed but one or more non-critical steps failed.</summary>
    PartialSuccess,

    /// <summary>A critical step failed, review the log before restarting.</summary>
    Failed,

    /// <summary>A condition was found that needs a specific manual repair path. No unsafe changes applied.</summary>
    ManualReviewNeeded,

    /// <summary>Repair was cancelled by the user before any changes were made.</summary>
    Cancelled
}

/// <summary>
/// Holds the full result of a repair session, including all steps and their outcomes.
/// </summary>
public class RepairResult
{
    public RepairOutcome Outcome { get; set; } = RepairOutcome.Cancelled;

    public List<RepairStep> Steps { get; set; } = new();

    public DateTime StartedAt { get; set; }

    public DateTime FinishedAt { get; set; }

    public bool WasDryRun { get; set; } = false;

    public string LogFilePath { get; set; } = string.Empty;

    /// <summary>Human-readable summary of the repair outcome shown in the final screen.</summary>
    public string SummaryMessage => Outcome switch
    {
        RepairOutcome.Success =>
            "Repair completed. Restart your PC, then check Windows Update again.",

        RepairOutcome.PartialSuccess =>
            "Cleanup Tool completed with some failed steps. Review the log before restarting.",

        RepairOutcome.Failed =>
            "Cleanup Tool completed with some failed steps. Review the log before restarting.",

        RepairOutcome.ManualReviewNeeded =>
            "Cleanup Tool found a condition that may need a specific repair path. No unsafe changes were applied automatically.",

        RepairOutcome.Cancelled =>
            "Repair was cancelled. No changes were made to your system.",

        _ => "Repair session ended. Review the log for details."
    };

    public int CompletedCount => Steps.Count(s => s.Status == StepStatus.Completed);
    public int FailedCount => Steps.Count(s => s.Status == StepStatus.Failed);
    public int SkippedCount => Steps.Count(s => s.Status == StepStatus.Skipped);
}