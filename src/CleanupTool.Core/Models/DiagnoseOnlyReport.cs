namespace CleanupTool.Models;

/// <summary>JSON-serialisable report written by DiagnoseOnlyRunner.</summary>
public class DiagnoseOnlyReport
{
    public string Timestamp { get; set; } = string.Empty;
    public string AppVersion { get; set; } = string.Empty;
    public string BuildStamp { get; set; } = string.Empty;
    public string WindowsVersion { get; set; } = string.Empty;
    public string OsBuild { get; set; } = string.Empty;
    public string Architecture { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public double FreeDiskSpaceGb { get; set; }
    public bool ScanCompleted { get; set; }
    public bool DiagnosisCompleted { get; set; }
    public string LogFilePath { get; set; } = string.Empty;
    public DiagnosisSummary? Diagnosis { get; set; }
    public bool SafetyVerified { get; set; }
    public bool ServicesNotTouched { get; set; }
    public bool FoldersNotRenamed { get; set; }
    public bool DismNotRun { get; set; }
    public bool SfcNotRun { get; set; }
    public bool BitsNotReset { get; set; }
    public bool RestorePointNotCreated { get; set; }
    public bool Passed { get; set; }
    public List<string> Errors { get; set; } = new();
}

/// <summary>Compact serialisable summary of a DiagnosisResult for JSON reports.</summary>
public class DiagnosisSummary
{
    public string LikelyCause { get; set; } = string.Empty;
    public string Confidence { get; set; } = string.Empty;
    public string WarningLevel { get; set; } = string.Empty;
    public bool ShouldContinueRepair { get; set; }
    public bool KnownIssueDetected { get; set; }
    public string? DetectedKnownIssueKb { get; set; }
    public List<string> Evidence { get; set; } = new();
    public List<string> RecommendedNextSteps { get; set; } = new();

    public static DiagnosisSummary FromResult(DiagnosisResult d) => new()
    {
        LikelyCause = d.LikelyCause,
        Confidence = d.Confidence.ToString(),
        WarningLevel = d.OverallWarningLevel.ToString(),
        ShouldContinueRepair = d.ShouldContinueRepair,
        KnownIssueDetected = d.KnownIssueDetected,
        DetectedKnownIssueKb = d.DetectedKnownIssueKb,
        Evidence = d.Findings
            .SelectMany(f => f.Evidence)
            .Select(e => e.Description)
            .Distinct()
            .ToList(),
        RecommendedNextSteps = d.TopRecommendations
            .Select(r => r.Action)
            .ToList()
    };
}
