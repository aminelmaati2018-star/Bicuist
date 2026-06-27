namespace CleanupTool.Models;

/// <summary>
/// Represents a point-in-time snapshot of the system state relevant to Windows Update health.
/// All values are read-only observations — no system changes are made when building this snapshot.
/// </summary>
public class SystemSnapshot
{
    // ── OS information ────────────────────────────────────────────────────────
    public string WindowsVersion { get; set; } = string.Empty;
    public string OsBuild { get; set; } = string.Empty;
    public string Architecture { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;

    // ── Runtime info ──────────────────────────────────────────────────────────
    public bool IsAdmin { get; set; } = false;
    public DateTime LastBootTime { get; set; }
    public long FreeDiskSpaceBytes { get; set; }
    public string FreeDiskSpaceDisplay => FormatBytes(FreeDiskSpaceBytes);

    // ── Windows Update service states ─────────────────────────────────────────
    public string WuauservStatus { get; set; } = "Unknown";
    public string BitsStatus { get; set; } = "Unknown";
    public string CryptSvcStatus { get; set; } = "Unknown";
    public string MsiServerStatus { get; set; } = "Unknown";

    // ── Stuck-update indicators (registry / folder checks) ────────────────────

    /// <summary>True if HKLM\...\WindowsUpdate\Auto Update\RebootRequired key exists.</summary>
    public bool RebootRequiredKeyExists { get; set; } = false;

    /// <summary>True if HKLM\...\Component Based Servicing\RebootPending key exists.</summary>
    public bool RebootPendingKeyExists { get; set; } = false;

    /// <summary>True if PendingFileRenameOperations value is present and non-empty.</summary>
    public bool PendingFileRenameExists { get; set; } = false;

    /// <summary>Size of C:\Windows\SoftwareDistribution\Download folder in bytes.</summary>
    public long SoftwareDistributionDownloadBytes { get; set; } = 0;
    public string SoftwareDistributionDownloadDisplay => FormatBytes(SoftwareDistributionDownloadBytes);

    /// <summary>Size of C:\Windows\SoftwareDistribution\DataStore folder in bytes.</summary>
    public long SoftwareDistributionDataStoreBytes { get; set; } = 0;

    /// <summary>True if C:\Windows\System32\catroot2 folder exists.</summary>
    public bool Catroot2Exists { get; set; } = false;

    // ── Update history ────────────────────────────────────────────────────────

    /// <summary>Recent Windows Update history entries, populated from COM/WMI where available.</summary>
    public List<UpdateHistoryEntry> RecentUpdateHistory { get; set; } = new();

    /// <summary>Most recent failed update entry, if any.</summary>
    public UpdateHistoryEntry? LatestFailedUpdate =>
        RecentUpdateHistory.FirstOrDefault(u => u.ResultCode == UpdateResultCode.Failed);

    // ── Known-issue matching ──────────────────────────────────────────────────

    /// <summary>KB number of a matched known issue, or null if none matched.</summary>
    public string? MatchedKnownIssueKb { get; set; } = null;

    // ── Derived assessment ────────────────────────────────────────────────────

    /// <summary>
    /// Overall detected-issue label shown in the UI.
    /// This is derived from the scan results — not hardcoded.
    /// </summary>
    public string DetectedIssueLabel
    {
        get
        {
            if (RebootRequiredKeyExists || RebootPendingKeyExists)
                return "Pending Windows Update state detected";

            if (LatestFailedUpdate != null)
                return "Failed update history detected";

            if (SoftwareDistributionDownloadBytes > 0)
                return "Windows Update cache found";

            return "No stuck update state detected yet";
        }
    }

    public bool RepairRecommended =>
        RebootRequiredKeyExists ||
        RebootPendingKeyExists ||
        LatestFailedUpdate != null ||
        SoftwareDistributionDownloadBytes > 50 * 1024 * 1024; // > 50 MB suggests leftover cache

    public DateTime CapturedAt { get; set; } = DateTime.Now;

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string FormatBytes(long bytes)
    {
        if (bytes < 0) return "Unknown";
        if (bytes == 0) return "0 B";
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < units.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {units[order]}";
    }
}

/// <summary>
/// Maps Windows Update COM result codes to a readable enum.
/// Values match IUpdateHistoryEntry.ResultCode from the Windows Update Agent API.
/// </summary>
public enum UpdateResultCode
{
    NotStarted = 0,
    InProgress = 1,
    Succeeded = 2,
    SucceededWithErrors = 3,
    Failed = 4,
    Aborted = 5,
    Unknown = -1
}

/// <summary>
/// A single entry from Windows Update history.
/// </summary>
public class UpdateHistoryEntry
{
    public string Title { get; set; } = string.Empty;
    public string KbArticleId { get; set; } = string.Empty;
    public UpdateResultCode ResultCode { get; set; } = UpdateResultCode.Unknown;
    public DateTime Date { get; set; }
    public string ResultDisplay => ResultCode switch
    {
        UpdateResultCode.Succeeded => "Succeeded",
        UpdateResultCode.SucceededWithErrors => "Succeeded with errors",
        UpdateResultCode.Failed => "Failed",
        UpdateResultCode.Aborted => "Aborted",
        UpdateResultCode.InProgress => "In progress",
        UpdateResultCode.NotStarted => "Not started",
        _ => "Unknown"
    };
}