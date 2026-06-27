using CleanupTool.Abstractions;
using CleanupTool.Models;

namespace CleanupTool.Presentation;

internal sealed class RepairStepController
{
    private readonly ILogService _log;
    private readonly IRepairEngine _engine;

    internal RepairStepController(ILogService log, IRepairEngine engine)
    {
        _log = log;
        _engine = engine;
    }

    internal bool ConfirmPreRepairWarnings(IMainView view)
    {
        if (view.Snapshot == null)
        {
            view.ShowInfo("Please run a scan first.", AppInfo.AppName);
            return false;
        }

        if (view.Diagnosis != null)
        {
            var btFinding = view.Diagnosis.Findings.FirstOrDefault(f =>
                f.Category == DiagnosisCategory.BitLockerTpmSecureBootIssue && f.Evidence.Count > 0);
            if (btFinding != null && !view.ShowYesNo(
                    "BitLocker, TPM, or Secure Boot related evidence was detected.\n\n" +
                    "Before continuing, make sure you have access to your BitLocker recovery key.\n\n" +
                    "Bicuist can reset Windows Update state, but it cannot fix TPM, firmware, " +
                    "Secure Boot, or encryption configuration problems.\n\n" +
                    "Recommended before repair:\n" +
                    "  Save or confirm your BitLocker recovery key\n" +
                    "  Check Windows Security > Device Encryption / BitLocker status\n" +
                    "  Check manufacturer firmware or BIOS guidance if a firmware update failed\n\n" +
                    "Do you want to continue?",
                    $"{AppInfo.AppName} - BitLocker / TPM Notice"))
                return false;

            var diskFinding = view.Diagnosis.Findings.FirstOrDefault(f =>
                f.Category == DiagnosisCategory.DiskOrFilesystemIssue &&
                f.Evidence.Count > 0 &&
                f.WarningLevel >= DiagnosisWarningLevel.Caution);
            if (diskFinding != null && !view.ShowYesNo(
                    "Disk or filesystem warning detected.\n\n" +
                    "Bicuist may clear Windows Update cache, but disk errors can require " +
                    "separate repair or backup first.\n\n" +
                    "Recommended before repair:\n" +
                    "  Back up important personal files\n" +
                    "  Free disk space on C: if it is low\n" +
                    "  Bicuist does not fix disk hardware failure\n\n" +
                    "Do you want to continue?",
                    $"{AppInfo.AppName} - Disk Warning"))
                return false;
        }

        return view.ShowOkCancel(
            $"{AppInfo.AppName} will reset Windows Update temporary files and run built-in Windows repair checks.\n\n" +
            "It will NOT:\n  Disable your antivirus\n  Remove personal files\n" +
            "  Uninstall programs\n  Install additional software\n\nDo you want to continue?",
            $"{AppInfo.AppName} - Confirm Repair");
    }

    internal async Task RunAsync(IMainView view, CancellationTokenSource repairCts)
    {
        if (!view.IsAdmin || view.RepairRunning || view.Snapshot == null) return;

        view.RepairRunning = true;
        view.SetControlsEnabled(false);
        view.ClearRepairChecklist();
        view.ResetProgressPanel();
        view.NavigateToStep(4);

        _log.BeginSession(view.IsDryRun);
        _log.Section("Repair started");
        _log.Info($"Dry-run: {(view.IsDryRun ? "YES" : "NO")}");
        view.SetRepairCancelVisible(true);

        try
        {
            var result = await _engine.RunAsync(
                view.Snapshot,
                view.IsDryRun,
                repairCts.Token,
                async message =>
                {
                    bool answer = false;
                    await view.InvokeOnUiAsync(async () =>
                    {
                        answer = view.ShowYesNo(message, $"{AppInfo.AppName} - Continue?");
                        await Task.CompletedTask;
                    });
                    return answer;
                });

            view.ShowPostRepairResult(result);
            view.NavigateToStep(5);
            view.ShowFinalResult(result);
        }
        catch (Exception ex)
        {
            _log.Error($"Repair threw an unhandled exception: {ex.Message}");
            view.ShowError(
                $"Repair encountered an error:\n\n{ex.Message}\n\nPlease review the log file.",
                $"{AppInfo.AppName} - Error");
            view.NavigateToStep(3);
        }
        finally
        {
            view.RepairRunning = false;
            view.SetRepairCancelVisible(false);
            view.SetControlsEnabled(true);
        }
    }
}
