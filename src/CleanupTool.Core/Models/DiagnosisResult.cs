namespace CleanupTool.Models;

/// <summary>
/// Confidence level for a diagnosis finding.
/// We never claim certainty — only likelihood based on observable evidence.
/// </summary>
public enum DiagnosisConfidence
{
    Low,     // Weak or indirect evidence — worth noting but not acting on alone
    Medium,  // Moderate evidence — likely this category is contributing
    High     // Strong, direct evidence — this category is almost certainly involved
}

/// <summary>
/// Warning level that controls what the UI shows before repair.
/// </summary>
public enum DiagnosisWarningLevel
{
    None,       // No special warning needed — normal repair path
    Advisory,   // Show information but repair can proceed normally
    Caution,    // Warn user before repair — this category may need extra care
    StopAndReview // Stop and recommend backup/OEM guidance before repair
}

/// <summary>
/// The 8 root-cause categories that Cleanup Tool can detect evidence for.
/// Multiple categories can be active simultaneously.
/// </summary>
public enum DiagnosisCategory
{
    UpdateCacheStateCorruption,   // Broken SoftwareDistribution/catroot2/pending state
    ComponentStoreCorruption,     // DISM detected or fixed component store issues
    SystemFileCorruption,         // SFC detected corrupt system files
    DiskOrFilesystemIssue,        // Low disk space, disk errors, SMART warnings
    DriverBiosFirmwareIssue,      // Driver update failures, OEM-specific blocks
    BitLockerTpmSecureBootIssue,  // BitLocker/TPM/Secure Boot interference
    KnownKbIssue,                 // Matches a known-issues.json entry
    UnknownOrMixedCause           // No strong signal or multiple weak signals
}

/// <summary>
/// A single piece of evidence supporting a diagnosis category.
/// Evidence is always based on observable, read-only system state.
/// </summary>
public class DiagnosisEvidence
{
    /// <summary>What was observed.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Where the evidence came from (registry key, folder, service, log, etc.).</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>The actual observed value if applicable (e.g. "true", "0x80070570", "Stopped").</summary>
    public string? ObservedValue { get; set; }
}

/// <summary>
/// A recommended next step for the user.
/// Steps are always safe actions — never destructive suggestions.
/// </summary>
public class DiagnosisRecommendation
{
    /// <summary>Short action text shown in the UI.</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Optional longer explanation.</summary>
    public string? Detail { get; set; }

    /// <summary>True if Cleanup Tool itself can perform or assist with this step.</summary>
    public bool ToolCanHelp { get; set; }
}

/// <summary>
/// Single category finding within a full diagnosis.
/// </summary>
public class DiagnosisFinding
{
    public DiagnosisCategory Category { get; set; }
    public string CategoryLabel { get; set; } = string.Empty;
    public DiagnosisConfidence Confidence { get; set; }
    public DiagnosisWarningLevel WarningLevel { get; set; }
    public List<DiagnosisEvidence> Evidence { get; set; } = new();
    public List<DiagnosisRecommendation> RecommendedNextSteps { get; set; } = new();

    /// <summary>What Cleanup Tool can do for this category.</summary>
    public string WhatTheToolCanFix { get; set; } = string.Empty;

    /// <summary>What requires manual, OEM, or Microsoft intervention.</summary>
    public string WhatNeedsManualOrOemFix { get; set; } = string.Empty;

    /// <summary>True if the user should continue with the repair for this finding.</summary>
    public bool ShouldContinueRepair { get; set; } = true;
}

/// <summary>
/// Full diagnosis result from DiagnosticAnalyzer.
///
/// IMPORTANT LANGUAGE RULE — enforced throughout this class:
/// Use "Likely cause", "Possible cause", "Evidence found", "Recommended next step".
/// Never use "guaranteed cause", "definitely fixed", "your disk is failing"
/// unless there is strong direct evidence (High confidence).
/// </summary>
public class DiagnosisResult
{
    public DateTime AnalyzedAt { get; set; } = DateTime.Now;

    /// <summary>Primary likely cause as plain text for the UI header.</summary>
    public string LikelyCause { get; set; } = "Unknown — not enough evidence to determine a likely cause";

    /// <summary>Confidence in the primary cause.</summary>
    public DiagnosisConfidence Confidence { get; set; } = DiagnosisConfidence.Low;

    /// <summary>Highest warning level across all findings.</summary>
    public DiagnosisWarningLevel OverallWarningLevel { get; set; } = DiagnosisWarningLevel.None;

    /// <summary>Whether repair should proceed (false = warn first / stop and review).</summary>
    public bool ShouldContinueRepair { get; set; } = true;

    /// <summary>All findings from the analysis, ordered by confidence descending.</summary>
    public List<DiagnosisFinding> Findings { get; set; } = new();

    /// <summary>Combined list of all unique recommended next steps, highest confidence first.</summary>
    public List<DiagnosisRecommendation> TopRecommendations { get; set; } = new();

    /// <summary>Any notes about what the analyzer could not check (e.g. no admin access).</summary>
    public List<string> AnalyzerNotes { get; set; } = new();

    /// <summary>True if a known KB issue was detected from known-issues.json.</summary>
    public bool KnownIssueDetected { get; set; }

    /// <summary>KB number if a known issue was detected. Never invented — only from file.</summary>
    public string? DetectedKnownIssueKb { get; set; }

    /// <summary>Summary line safe for display in the UI.</summary>
    public string SummaryForDisplay()
    {
        if (Findings.Count == 0)
            return "Based on the evidence found: no specific cause could be determined.";

        var primary = Findings[0];
        string conf = Confidence switch
        {
            DiagnosisConfidence.High   => "Likely cause",
            DiagnosisConfidence.Medium => "Possible cause",
            _                          => "Weak signal"
        };
        return $"{conf}: {LikelyCause}";
    }
}