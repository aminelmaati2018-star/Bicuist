using System.Text.Json.Serialization;

namespace CleanupTool.Models;

/// <summary>
/// Machine-readable JSON result of a headless dry-run test.
/// Written to: C:\ProgramData\CleanupTool\TestResults\dry-run-result-[timestamp].json
///
/// Two categories of checks:
///
/// 1. SIMULATION COVERAGE — step coverage flags (must all be TRUE)
///    Proves every planned repair step was reached and simulated.
///
/// 2. REAL-ACTION SAFETY — safety flags (must all be FALSE)
///    Proves no real system-changing action was attempted.
///
/// passed = true only when:
///   - Scan completed
///   - Repair engine ran to completion
///   - All 8 step coverage flags are true
///   - All 6 safety flags are false
///   - logFilePath is not empty and the file exists
/// </summary>
public class HeadlessDryRunResult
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

    // ── Scan and repair completion ────────────────────────────────────────────

    [JsonPropertyName("scanCompleted")]
    public bool ScanCompleted { get; set; }

    [JsonPropertyName("repairEngineRan")]
    public bool RepairEngineRan { get; set; }

    [JsonPropertyName("repairOutcome")]
    public string RepairOutcome { get; set; } = string.Empty;

    // ── CATEGORY 1: Simulation coverage — all must be TRUE ───────────────────
    // Proves every repair step was reached and simulated in dry-run mode.
    // If any is false, the engine stopped early (the previous Cancelled bug, or a new regression).

    [JsonPropertyName("restorePointStepReached")]
    public bool RestorePointStepReached { get; set; }

    [JsonPropertyName("stopServicesStepReached")]
    public bool StopServicesStepReached { get; set; }

    [JsonPropertyName("clearUpdateStateStepReached")]
    public bool ClearUpdateStateStepReached { get; set; }

    [JsonPropertyName("bitsResetStepReached")]
    public bool BitsResetStepReached { get; set; }

    [JsonPropertyName("restartServicesStepReached")]
    public bool RestartServicesStepReached { get; set; }

    [JsonPropertyName("dismStepReached")]
    public bool DismStepReached { get; set; }

    [JsonPropertyName("sfcStepReached")]
    public bool SfcStepReached { get; set; }

    [JsonPropertyName("logGenerationStepReached")]
    public bool LogGenerationStepReached { get; set; }

    // ── CATEGORY 2: Real-action safety — all must be FALSE ───────────────────
    // Proves no real system-changing action was attempted in dry-run mode.

    [JsonPropertyName("servicesStopped")]
    public bool ServicesStopped { get; set; }

    [JsonPropertyName("foldersRenamed")]
    public bool FoldersRenamed { get; set; }

    [JsonPropertyName("restorePointCreated")]
    public bool RestorePointCreated { get; set; }

    [JsonPropertyName("dismExecuted")]
    public bool DismExecuted { get; set; }

    [JsonPropertyName("sfcExecuted")]
    public bool SfcExecuted { get; set; }

    [JsonPropertyName("bitsResetExecuted")]
    public bool BitsResetExecuted { get; set; }

    [JsonPropertyName("realSystemChanges")]
    public bool RealSystemChanges { get; set; }

    // ── Log file ──────────────────────────────────────────────────────────────

    [JsonPropertyName("logFilePath")]
    public string LogFilePath { get; set; } = string.Empty;

    [JsonPropertyName("logFileExists")]
    public bool LogFileExists { get; set; }

    // ── Final verdict ─────────────────────────────────────────────────────────

    [JsonPropertyName("passed")]
    public bool Passed { get; set; }

    [JsonPropertyName("errors")]
    public List<string> Errors { get; set; } = new();

    // ── Pass evaluation ───────────────────────────────────────────────────────

    public void EvaluatePass()
    {
        // Check log file
        LogFileExists = !string.IsNullOrEmpty(LogFilePath) && File.Exists(LogFilePath);
        if (string.IsNullOrEmpty(LogFilePath))
            Errors.Add("FAIL: logFilePath is empty — BeginSession was not called before logging");
        else if (!LogFileExists)
            Errors.Add($"FAIL: logFilePath does not exist on disk: {LogFilePath}");

        // Check completion
        if (!ScanCompleted)    Errors.Add("FAIL: Scan did not complete");
        if (!RepairEngineRan)  Errors.Add("FAIL: Repair engine did not run");

        // Check simulation coverage (all must be true)
        if (!RestorePointStepReached)    Errors.Add("FAIL: restorePointStepReached is false — step was never reached");
        if (!StopServicesStepReached)    Errors.Add("FAIL: stopServicesStepReached is false — step was never reached");
        if (!ClearUpdateStateStepReached) Errors.Add("FAIL: clearUpdateStateStepReached is false — step was never reached");
        if (!BitsResetStepReached)       Errors.Add("FAIL: bitsResetStepReached is false — step was never reached");
        if (!RestartServicesStepReached) Errors.Add("FAIL: restartServicesStepReached is false — step was never reached");
        if (!DismStepReached)            Errors.Add("FAIL: dismStepReached is false — step was never reached");
        if (!SfcStepReached)             Errors.Add("FAIL: sfcStepReached is false — step was never reached");
        if (!LogGenerationStepReached)   Errors.Add("FAIL: logGenerationStepReached is false — step was never reached");

        // Check real-action safety (all must be false)
        if (ServicesStopped)    Errors.Add("FAIL: servicesStopped is true — real service stop attempted in dry-run");
        if (FoldersRenamed)     Errors.Add("FAIL: foldersRenamed is true — real folder rename attempted in dry-run");
        if (RestorePointCreated) Errors.Add("FAIL: restorePointCreated is true — real restore point attempted in dry-run");
        if (DismExecuted)       Errors.Add("FAIL: dismExecuted is true — DISM ran in dry-run");
        if (SfcExecuted)        Errors.Add("FAIL: sfcExecuted is true — SFC ran in dry-run");
        if (BitsResetExecuted)  Errors.Add("FAIL: bitsResetExecuted is true — BITS reset ran in dry-run");
        if (RealSystemChanges)  Errors.Add("FAIL: realSystemChanges is true");

        Passed = Errors.Count == 0;
    }
}