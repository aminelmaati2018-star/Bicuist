using CleanupTool.Abstractions;

namespace CleanupTool.Presentation;

internal sealed class MainPresenter : IMainPresenter
{
    private readonly IMainView _view;
    private readonly ScanStepController _scan;
    private readonly RepairStepController _repair;
    private readonly IAdminService _admin;
    private readonly ILogService _log;

    private CancellationTokenSource? _scanCts;
    private CancellationTokenSource? _repairCts;

    public MainPresenter(
        IMainView view,
        ScanStepController scan,
        RepairStepController repair,
        IAdminService admin,
        ILogService log)
    {
        _view = view;
        _scan = scan;
        _repair = repair;
        _admin = admin;
        _log = log;
    }

    public async Task RunScanAsync()
    {
        _scanCts?.Cancel();
        _scanCts = new CancellationTokenSource();
        await _scan.RunAsync(_view, _scanCts);
    }

    public async Task StartRepairAsync()
    {
        if (!_repair.ConfirmPreRepairWarnings(_view)) return;
        _repairCts = new CancellationTokenSource();
        await _repair.RunAsync(_view, _repairCts);
    }

    public void CancelScan()
    {
        if (_view.ScanState == ScanState.Scanning)
            _scanCts?.Cancel();
    }

    public void CancelRepair()
    {
        if (!_view.ShowYesNo(
                "Stop the repair?\n\nDISM or SFC may still be running in the background for a few seconds after stopping.",
                $"{AppInfo.AppName} — Stop repair"))
            return;

        _log.Warn("Repair stopped by user.");
        _view.AppendLog("Repair stopped by user.");
        _repairCts?.Cancel();
        _view.SetRepairCancelVisible(false);
    }

    public void RestartAsAdmin()
    {
        if (!_admin.RestartAsAdmin())
            _view.ShowError(
                "Could not restart as administrator.\n\n" +
                "You may have declined the UAC prompt, or administrator access is not available.",
                AppInfo.AppName);
        else
            Application.Exit();
    }

    public bool ConfirmExit()
    {
        if (!_view.RepairRunning) return true;
        if (!_view.ShowYesNo(
                "A repair is currently running.\n\nAre you sure you want to exit?",
                $"{AppInfo.AppName} - Exit"))
            return false;
        _repairCts?.Cancel();
        return true;
    }

    public bool ConfirmFormClosing()
    {
        if (!_view.RepairRunning) return true;
        if (!_view.ShowYesNo(
                "A repair is currently running.\n\nStop it and close?",
                $"{AppInfo.AppName} — Close"))
            return false;
        _repairCts?.Cancel();
        _scanCts?.Cancel();
        return true;
    }
}
