using System.Management;
using System.Runtime.InteropServices;
using CleanupTool.Abstractions;
using CleanupTool.Models;
using Microsoft.Win32;

namespace CleanupTool.Services;

/// <summary>
/// Gathers read-only system information for display in the system summary panel.
/// No changes are made to the system by this service.
/// </summary>
public sealed class SystemInfoService : ISystemInfoService
{
    private readonly ILogService _log;
    private readonly IAdminService _admin;

    public SystemInfoService(ILogService log, IAdminService admin)
    {
        _log = log;
        _admin = admin;
    }

    /// <summary>
    /// Builds a full SystemSnapshot with OS info, disk info, service states,
    /// registry indicators, and Windows Update history.
    /// All operations are read-only.
    /// </summary>
    public SystemSnapshot BuildSnapshot()
    {
        var snap = new SystemSnapshot
        {
            CapturedAt = DateTime.Now
        };

        CollectOsInfo(snap);
        CollectDiskInfo(snap);
        CollectServiceStates(snap);
        CollectRegistryIndicators(snap);
        CollectFolderInfo(snap);
        CollectUpdateHistory(snap);

        return snap;
    }

    // ── OS info ───────────────────────────────────────────────────────────────

    private void CollectOsInfo(SystemSnapshot snap)
    {
        try
        {
            snap.MachineName = Environment.MachineName;
            snap.Architecture = RuntimeInformation.OSArchitecture.ToString();
            snap.IsAdmin = _admin.IsRunningAsAdmin();

            // Windows version from registry (more reliable than Environment.OSVersion for display)
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion");

            if (key != null)
            {
                string productName = key.GetValue("ProductName") as string ?? "Windows";
                string displayVersion = key.GetValue("DisplayVersion") as string ?? "";
                string currentBuild = key.GetValue("CurrentBuild") as string ?? "";
                string ubr = key.GetValue("UBR")?.ToString() ?? "";

                snap.WindowsVersion = string.IsNullOrEmpty(displayVersion)
                    ? productName
                    : $"{productName} {displayVersion}";

                snap.OsBuild = string.IsNullOrEmpty(ubr)
                    ? currentBuild
                    : $"{currentBuild}.{ubr}";
            }
            else
            {
                snap.WindowsVersion = RuntimeInformation.OSDescription;
                snap.OsBuild = Environment.OSVersion.Version.ToString();
            }

            // Last boot time via WMI (safe read-only call)
            snap.LastBootTime = GetLastBootTime();
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not collect full OS info: {ex.Message}");
            snap.WindowsVersion = Environment.OSVersion.VersionString;
            snap.OsBuild = Environment.OSVersion.Version.ToString();
        }
    }

    private DateTime GetLastBootTime()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT LastBootUpTime FROM Win32_OperatingSystem");
            foreach (ManagementObject obj in searcher.Get())
            {
                string raw = obj["LastBootUpTime"]?.ToString() ?? "";
                if (!string.IsNullOrEmpty(raw))
                    return ManagementDateTimeConverter.ToDateTime(raw);
            }
        }
        catch
        {
            // WMI not available — fall back to TickCount
            return DateTime.Now - TimeSpan.FromMilliseconds(Environment.TickCount64);
        }
        return DateTime.Now - TimeSpan.FromMilliseconds(Environment.TickCount64);
    }

    // ── Disk info ─────────────────────────────────────────────────────────────

    private void CollectDiskInfo(SystemSnapshot snap)
    {
        try
        {
            var drive = new DriveInfo("C");
            snap.FreeDiskSpaceBytes = drive.AvailableFreeSpace;
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not read C: drive info: {ex.Message}");
            snap.FreeDiskSpaceBytes = -1;
        }
    }

    // ── Service states ────────────────────────────────────────────────────────

    private void CollectServiceStates(SystemSnapshot snap)
    {
        snap.WuauservStatus = GetServiceStatus("wuauserv");
        snap.BitsStatus = GetServiceStatus("bits");
        snap.CryptSvcStatus = GetServiceStatus("cryptsvc");
        snap.MsiServerStatus = GetServiceStatus("msiserver");
    }

    private string GetServiceStatus(string serviceName)
    {
        try
        {
            using var svc = new System.ServiceProcess.ServiceController(serviceName);
            return svc.Status.ToString();
        }
        catch
        {
            return "Not found";
        }
    }

    // ── Registry indicators ───────────────────────────────────────────────────

    private void CollectRegistryIndicators(SystemSnapshot snap)
    {
        // Check RebootRequired key
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
            snap.RebootRequiredKeyExists = key != null;
        }
        catch
        {
            snap.RebootRequiredKeyExists = false;
        }

        // Check RebootPending key (Component Based Servicing)
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending");
            snap.RebootPendingKeyExists = key != null;
        }
        catch
        {
            snap.RebootPendingKeyExists = false;
        }

        // Check PendingFileRenameOperations
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\Session Manager");
            var value = key?.GetValue("PendingFileRenameOperations");
            snap.PendingFileRenameExists = value != null &&
                value is string[] arr && arr.Length > 0;
        }
        catch
        {
            snap.PendingFileRenameExists = false;
        }
    }

    // ── Folder info ───────────────────────────────────────────────────────────

    private void CollectFolderInfo(SystemSnapshot snap)
    {
        snap.SoftwareDistributionDownloadBytes =
            GetFolderSizeBytes(@"C:\Windows\SoftwareDistribution\Download");

        snap.SoftwareDistributionDataStoreBytes =
            GetFolderSizeBytes(@"C:\Windows\SoftwareDistribution\DataStore");

        snap.Catroot2Exists =
            Directory.Exists(@"C:\Windows\System32\catroot2");
    }

    private long GetFolderSizeBytes(string path)
    {
        try
        {
            if (!Directory.Exists(path)) return 0;
            long total = 0;
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try
                {
                    total += new FileInfo(file).Length;
                }
                catch
                {
                    // Some files may be locked — skip silently
                }
            }
            return total;
        }
        catch
        {
            return 0;
        }
    }

    // ── Windows Update history ────────────────────────────────────────────────

    private void CollectUpdateHistory(SystemSnapshot snap)
    {
        // We use PowerShell to query update history via the Windows Update COM API.
        // This is a safe read-only query — no changes are made.
        // We limit to the last 20 entries to avoid slow queries.
        try
        {
            snap.RecentUpdateHistory = QueryUpdateHistoryViaPowerShell();
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not read Windows Update history: {ex.Message}");
            snap.RecentUpdateHistory = new List<UpdateHistoryEntry>();
        }
    }

    private List<UpdateHistoryEntry> QueryUpdateHistoryViaPowerShell()
    {
        var results = new List<UpdateHistoryEntry>();

        // PowerShell script to read Windows Update history using the WUA COM API.
        // This is a standard, documented, safe read-only API call.
        string script = @"
$session = New-Object -ComObject Microsoft.Update.Session
$searcher = $session.CreateUpdateSearcher()
$count = $searcher.GetTotalHistoryCount()
if ($count -gt 20) { $count = 20 }
if ($count -le 0) { exit 0 }
$history = $searcher.QueryHistory(0, $count)
foreach ($entry in $history) {
    $kb = ''
    if ($entry.Title -match 'KB(\d+)') { $kb = $Matches[1] }
    Write-Output ('{0}|{1}|{2}|{3}' -f $entry.Date.ToString('o'), [int]$entry.ResultCode, $kb, ($entry.Title -replace '\|', ' '))
}";

        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NonInteractive -NoProfile -ExecutionPolicy Bypass -Command \"{script.Replace("\"", "\\\"")}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var proc = System.Diagnostics.Process.Start(psi)!;
            string output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit(15000); // 15-second timeout

            foreach (var line in output.Split('\n'))
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed)) continue;

                var parts = trimmed.Split('|');
                if (parts.Length < 4) continue;

                if (!DateTime.TryParse(parts[0], out var date)) date = DateTime.MinValue;
                if (!int.TryParse(parts[1], out var code)) code = -1;

                results.Add(new UpdateHistoryEntry
                {
                    Date = date,
                    ResultCode = (UpdateResultCode)code,
                    KbArticleId = parts[2],
                    Title = parts[3]
                });
            }
        }
        catch (Exception ex)
        {
            _log.Warn($"Windows Update history PowerShell query failed: {ex.Message}");
        }

        return results;
    }
}