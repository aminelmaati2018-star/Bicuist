namespace CleanupTool.Models;

/// <summary>
/// Tracks two categories of dry-run test data:
///
/// 1. SIMULATION COVERAGE — proves every planned repair step was reached and simulated.
///    All coverage flags must be TRUE after a valid dry-run.
///
/// 2. REAL-ACTION SAFETY — proves no real system-changing action was attempted.
///    All safety flags must be FALSE after a valid dry-run.
///
/// The tracker does not prevent actions — it observes and reports.
/// It is used by the headless dry-run test to verify dry-run correctness.
/// </summary>
public class DryRunSafetyTracker
{
    // ── CATEGORY 1: Simulation coverage ──────────────────────────────────────
    // These flags prove every step was actually REACHED during the dry-run.
    // Set at the START of each step's action, before the if (dryRun) branch.
    // All must be TRUE after a complete successful dry-run.

    public bool RestorePointStepReached { get; private set; }
    public bool StopServicesStepReached { get; private set; }
    public bool ClearUpdateStateStepReached { get; private set; }
    public bool BitsResetStepReached { get; private set; }
    public bool RestartServicesStepReached { get; private set; }
    public bool DismStepReached { get; private set; }
    public bool SfcStepReached { get; private set; }
    public bool LogGenerationStepReached { get; private set; }

    public bool AllStepsReached =>
        RestorePointStepReached &&
        StopServicesStepReached &&
        ClearUpdateStateStepReached &&
        BitsResetStepReached &&
        RestartServicesStepReached &&
        DismStepReached &&
        SfcStepReached &&
        LogGenerationStepReached;

    public void RecordRestorePointStepReached() => RestorePointStepReached = true;
    public void RecordStopServicesStepReached() => StopServicesStepReached = true;
    public void RecordClearUpdateStateStepReached() => ClearUpdateStateStepReached = true;
    public void RecordBitsResetStepReached() => BitsResetStepReached = true;
    public void RecordRestartServicesStepReached() => RestartServicesStepReached = true;
    public void RecordDismStepReached() => DismStepReached = true;
    public void RecordSfcStepReached() => SfcStepReached = true;
    public void RecordLogGenerationStepReached() => LogGenerationStepReached = true;

    public List<string> GetMissingSteps()
    {
        var missing = new List<string>();
        if (!RestorePointStepReached)    missing.Add("MISSING: restorePointStepReached — step was never reached");
        if (!StopServicesStepReached)    missing.Add("MISSING: stopServicesStepReached — step was never reached");
        if (!ClearUpdateStateStepReached) missing.Add("MISSING: clearUpdateStateStepReached — step was never reached");
        if (!BitsResetStepReached)       missing.Add("MISSING: bitsResetStepReached — step was never reached");
        if (!RestartServicesStepReached) missing.Add("MISSING: restartServicesStepReached — step was never reached");
        if (!DismStepReached)            missing.Add("MISSING: dismStepReached — step was never reached");
        if (!SfcStepReached)             missing.Add("MISSING: sfcStepReached — step was never reached");
        if (!LogGenerationStepReached)   missing.Add("MISSING: logGenerationStepReached — step was never reached");
        return missing;
    }

    // ── CATEGORY 2: Real-action safety ───────────────────────────────────────
    // These flags prove no real system-changing action was ATTEMPTED during dry-run.
    // Set in the REAL-action branch (else block) of each guarded operation.
    // All must be FALSE after a valid dry-run.

    public bool AttemptedServiceStop { get; private set; }
    public bool AttemptedFolderRename { get; private set; }
    public bool AttemptedRestorePoint { get; private set; }
    public bool AttemptedDism { get; private set; }
    public bool AttemptedSfc { get; private set; }
    public bool AttemptedBitsReset { get; private set; }

    public bool AttemptedRealSystemChange =>
        AttemptedServiceStop ||
        AttemptedFolderRename ||
        AttemptedRestorePoint ||
        AttemptedDism ||
        AttemptedSfc ||
        AttemptedBitsReset;

    public void RecordServiceStop() => AttemptedServiceStop = true;
    public void RecordFolderRename() => AttemptedFolderRename = true;
    public void RecordRestorePoint() => AttemptedRestorePoint = true;
    public void RecordDism() => AttemptedDism = true;
    public void RecordSfc() => AttemptedSfc = true;
    public void RecordBitsReset() => AttemptedBitsReset = true;

    public List<string> GetViolations()
    {
        var violations = new List<string>();
        if (AttemptedServiceStop)   violations.Add("VIOLATION: Service stop was attempted in dry-run mode");
        if (AttemptedFolderRename)  violations.Add("VIOLATION: Folder rename was attempted in dry-run mode");
        if (AttemptedRestorePoint)  violations.Add("VIOLATION: Restore point creation was attempted in dry-run mode");
        if (AttemptedDism)          violations.Add("VIOLATION: DISM was executed in dry-run mode");
        if (AttemptedSfc)           violations.Add("VIOLATION: SFC was executed in dry-run mode");
        if (AttemptedBitsReset)     violations.Add("VIOLATION: BITS reset was executed in dry-run mode");
        return violations;
    }
}