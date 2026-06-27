using CleanupTool.Abstractions;
using CleanupTool.Configuration;
using CleanupTool.Models;
using CleanupTool.Presentation;
using CleanupTool.Services;
using Microsoft.Extensions.Options;

namespace CleanupTool;

public partial class MainForm : Form
{
    private readonly ILogService _logService;
    private readonly ISystemInfoService _sysInfo;
    private readonly IWindowsUpdateDetector _detector;
    private readonly IRepairEngine _engine;
    private readonly IDiagnosticAnalyzer _analyzer;
    private readonly IAdminService _admin;
    private readonly IOptions<ApplicationOptions> _options;
    private MainPresenter? _presenter;
    private bool _ready;
    private MainPresenter Presenter => _presenter ?? throw new InvalidOperationException("Main form is still initializing.");

    internal SystemSnapshot? _snapshot;
    internal DiagnosisResult? _diagnosis;
    internal List<RepairStep>? _repairSteps;
    internal bool _isAdmin;
    internal ScanState _scanState = ScanState.NotStarted;
    internal bool _repairRunning;
    internal int _currentStep = 1;

    public MainForm(
        ILogService logService,
        ISystemInfoService sysInfo,
        IWindowsUpdateDetector detector,
        IRepairEngine engine,
        IDiagnosticAnalyzer analyzer,
        IAdminService admin,
        IOptions<ApplicationOptions> options)
    {
        _logService = logService;
        _sysInfo = sysInfo;
        _detector = detector;
        _engine = engine;
        _analyzer = analyzer;
        _admin = admin;
        _options = options;
        Text = AppInfo.AppName;

        InitializeComponent();

        var resultsController = new ResultsStepController();
        var scanController = new ScanStepController(_logService, _sysInfo, _detector, _analyzer, _options, resultsController);
        var repairController = new RepairStepController(_logService, _engine);
        _presenter = new MainPresenter(this, scanController, repairController, _admin, _logService);

        WireServices();
        ApplyAdminState();
        TryRestoreLastScan(resultsController);
        NavigateToStep(1, allowDuringInit: true);
        _ready = true;

        Shown += OnMainFormShown;
    }

    private void OnMainFormShown(object? sender, EventArgs e)
    {
        Shown -= OnMainFormShown;
        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;
        if (Width < MinimumSize.Width || Height < MinimumSize.Height)
            Size = MinimumSize;
        CenterToScreen();
        AppendLog($"[BUILD: {AppInfo.BuildStamp}]");
        AppendLog($"{AppInfo.AppName} ready. Click 'Start safe scan' to begin.");
        StartupReadySignal.MarkReady();
        StartupLog.Write("MainForm interactive");
    }

    private void WireServices()
    {
        _isAdmin = _admin.IsRunningAsAdmin();

        _logService.OnLogLine += line =>
        {
            if (InvokeRequired) BeginInvoke(() => AppendLog(line));
            else AppendLog(line);
        };

        _engine.OnStepUpdated += step =>
        {
            if (InvokeRequired)
                BeginInvoke(() => { ((IMainView)this).UpdateRepairStep(step); UpdateProgressPanel(step); });
            else
            {
                ((IMainView)this).UpdateRepairStep(step);
                UpdateProgressPanel(step);
            }
        };
    }

    private void TryRestoreLastScan(ResultsStepController results)
    {
        var saved = ScanSessionStore.TryLoad();
        if (saved?.Snapshot == null) return;

        _snapshot = saved.Snapshot;
        _scanState = ScanState.Completed;
        BuildChecklistUI();
        results.BindAll(this, saved.Snapshot, null, saved.DetectedLabel);
        ApplyScanStateUI();
        if (_isAdmin) btnStartRepair.Enabled = true;
        AppendLog($"Restored previous scan from {saved.SavedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm}. Click 'View results' to review.");
    }

    private void btnScan_Click(object sender, EventArgs e)
    {
        if (!_ready) return;
        if (_scanState == ScanState.Scanning) { Presenter.CancelScan(); return; }
        _ = Presenter.RunScanAsync();
    }

    private void btnScanAgain_Click(object sender, EventArgs e)
    {
        if (!_ready) return;
        _ = Presenter.RunScanAsync();
    }

    private void btnViewResults_Click(object sender, EventArgs e)
    {
        if (!_ready) return;
        NavigateToStep(2);
    }

    private async void btnStartRepair_Click(object sender, EventArgs e)
    {
        if (!_ready) return;
        await Presenter.StartRepairAsync();
    }

    private void btnCancelRepair_Click(object sender, EventArgs e)
    {
        if (!_ready) return;
        Presenter.CancelRepair();
    }

    private void btnRestartAsAdmin_Click(object sender, EventArgs e)
    {
        if (!_ready) return;
        Presenter.RestartAsAdmin();
    }

    private void btnOpenLog_Click(object sender, EventArgs e)
    {
        if (!_ready) return;
        _logService.OpenLogFolder();
    }

    private void btnExit_Click(object sender, EventArgs e)
    {
        if (!_ready) return;
        if (Presenter.ConfirmExit()) Application.Exit();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_ready && e.CloseReason == CloseReason.UserClosing && !Presenter.ConfirmFormClosing())
        {
            e.Cancel = true;
            return;
        }

        base.OnFormClosing(e);
    }

    private void AppendLog(string text)
    {
        if (rtbLog.Lines.Length > 5000) rtbLog.Clear();
        rtbLog.AppendText(text + Environment.NewLine);
        rtbLog.SelectionStart = rtbLog.TextLength;
        rtbLog.ScrollToCaret();
    }
}

internal enum ScanState
{
    NotStarted,
    Scanning,
    Completed,
    Failed
}
