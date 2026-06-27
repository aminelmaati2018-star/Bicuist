namespace CleanupTool.Models;

/// <summary>
/// Represents the execution status of a single repair step.
/// </summary>
public enum StepStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Skipped
}

/// <summary>
/// Represents a single step in the repair process.
/// Each step has a name, description, current status, and optional output/error details.
/// </summary>
public class RepairStep
{
    /// <summary>Short display name shown in the checklist panel.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Longer description of what this step does.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Current execution status of this step.</summary>
    public StepStatus Status { get; set; } = StepStatus.Pending;

    /// <summary>Output captured from this step (command output, info messages).</summary>
    public string Output { get; set; } = string.Empty;

    /// <summary>Error detail if this step failed.</summary>
    public string ErrorDetail { get; set; } = string.Empty;

    /// <summary>When this step started running.</summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>When this step finished (completed, failed, or skipped).</summary>
    public DateTime? FinishedAt { get; set; }

    /// <summary>Whether this step is critical. If critical and failed, the final result will reflect that.</summary>
    public bool IsCritical { get; set; } = false;

    /// <summary>Whether the user chose to skip this step.</summary>
    public bool UserSkipped { get; set; } = false;

    public override string ToString() =>
        $"[{Status}] {Name}" + (string.IsNullOrEmpty(ErrorDetail) ? "" : $" — {ErrorDetail}");
}