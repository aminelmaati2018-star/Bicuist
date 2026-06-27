using CleanupTool.Abstractions;
using CleanupTool.Models;

namespace CleanupTool.Services;

/// <summary>
/// Evaluates the system snapshot and produces a human-readable summary
/// of the detected Windows Update state.
/// </summary>
public sealed class WindowsUpdateDetector : IWindowsUpdateDetector
{
    private readonly ILogService _log;

    public WindowsUpdateDetector(ILogService log)
    {
        _log = log;
    }

    /// <summary>
    /// Logs a detailed breakdown of the detected state based on the snapshot.
    /// Returns a short label for the Detected Issue panel.
    /// </summary>
    public string LogAndDescribeState(SystemSnapshot snap)
    {
        _log.Section("Windows Update State Detection");

        // Registry indicators
        _log.Info($"RebootRequired registry key: {(snap.RebootRequiredKeyExists ? "EXISTS — pending reboot for Windows Update" : "not found")}");
        _log.Info($"RebootPending (CBS) registry key: {(snap.RebootPendingKeyExists ? "EXISTS — component-based servicing pending reboot" : "not found")}");
        _log.Info($"PendingFileRenameOperations: {(snap.PendingFileRenameExists ? "EXISTS — files pending rename on reboot" : "not found")}");

        // Folder sizes
        _log.Info($"SoftwareDistribution\\Download: {snap.SoftwareDistributionDownloadDisplay}");
        _log.Info($"SoftwareDistribution\\DataStore: {FormatBytes(snap.SoftwareDistributionDataStoreBytes)}");
        _log.Info($"catroot2 folder: {(snap.Catroot2Exists ? "exists" : "not found")}");

        // Service states
        _log.Info($"wuauserv (Windows Update): {snap.WuauservStatus}");
        _log.Info($"bits (BITS): {snap.BitsStatus}");
        _log.Info($"cryptsvc (Cryptographic Services): {snap.CryptSvcStatus}");
        _log.Info($"msiserver (Windows Installer): {snap.MsiServerStatus}");

        // Update history
        if (snap.RecentUpdateHistory.Count > 0)
        {
            _log.Info($"Recent update history: {snap.RecentUpdateHistory.Count} entries");
            foreach (var entry in snap.RecentUpdateHistory.Take(5))
            {
                string kb = string.IsNullOrEmpty(entry.KbArticleId) ? "(no KB)" : $"KB{entry.KbArticleId}";
                _log.Info($"  [{entry.Date:yyyy-MM-dd}] {entry.ResultDisplay} — {kb} — {entry.Title}");
            }
        }
        else
        {
            _log.Info("Recent update history: none found or could not be read");
        }

        // Failed update
        if (snap.LatestFailedUpdate != null)
        {
            string kb = string.IsNullOrEmpty(snap.LatestFailedUpdate.KbArticleId)
                ? "(KB not identified)"
                : $"KB{snap.LatestFailedUpdate.KbArticleId}";
            _log.Warn($"Latest failed update: {kb} — {snap.LatestFailedUpdate.Title} on {snap.LatestFailedUpdate.Date:yyyy-MM-dd}");
        }

        // Known issue match
        if (!string.IsNullOrEmpty(snap.MatchedKnownIssueKb))
        {
            _log.Warn($"Known affected update detected: {snap.MatchedKnownIssueKb}");
        }

        // Final label
        string label = snap.DetectedIssueLabel;
        _log.Info($"Detected issue label: {label}");

        if (snap.RepairRecommended)
            _log.Info("Repair recommended: YES");
        else
            _log.Info("Repair recommended: no strong indicators found (repair still available if user wants it)");

        return label;
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes <= 0) return "0 B";
        string[] units = { "B", "KB", "MB", "GB" };
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < units.Length - 1) { order++; size /= 1024; }
        return $"{size:0.##} {units[order]}";
    }
}