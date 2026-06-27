using CleanupTool.Abstractions;
using CleanupTool.Configuration;
using CleanupTool.Models;
using CleanupTool.Services;
using Microsoft.Extensions.Options;

namespace CleanupTool.Presentation;

internal sealed class ScanStepController
{
    private readonly ILogService _log;
    private readonly ISystemInfoService _sysInfo;
    private readonly IWindowsUpdateDetector _detector;
    private readonly IDiagnosticAnalyzer _analyzer;
    private readonly ApplicationOptions _options;
    private readonly ResultsStepController _results;

    internal ScanStepController(
        ILogService log,
        ISystemInfoService sysInfo,
        IWindowsUpdateDetector detector,
        IDiagnosticAnalyzer analyzer,
        IOptions<ApplicationOptions> options,
        ResultsStepController results)
    {
        _log = log;
        _sysInfo = sysInfo;
        _detector = detector;
        _analyzer = analyzer;
        _options = options.Value;
        _results = results;
    }

    internal async Task RunAsync(IMainView view, CancellationTokenSource scanCts)
    {
        if (view.ScanState == ScanState.Scanning || view.RepairRunning) return;

        var myScanCts = scanCts;
        view.ScanState = ScanState.Scanning;
        view.ApplyScanStateUI();
        await Task.Delay(1);

        _log.BeginSession(view.IsDryRun);
        view.AppendLog("Safe scan started.");
        view.AppendLog($"Admin: {(view.IsAdmin ? "YES" : "NO")} | Dry-run: {(view.IsDryRun ? "YES" : "NO")}");

        try
        {
            if (myScanCts.IsCancellationRequested) { view.ScanState = ScanState.NotStarted; return; }

            view.SetScanStatus("Checking Windows Update services...");
            view.AppendLog("Checking Windows Update services...");
            await Task.Delay(1);
            var snapshot = await Task.Run(() => _sysInfo.BuildSnapshot());
            view.Snapshot = snapshot;

            if (myScanCts.IsCancellationRequested) { view.ScanState = ScanState.NotStarted; return; }

            view.SetScanStatus("Checking pending reboot state...");
            view.AppendLog("Checking pending reboot state...");
            await Task.Delay(1);
            snapshot.MatchedKnownIssueKb = Services.RepairEngine.CheckKnownIssues(snapshot, _options.KnownIssuesPath);

            view.SetScanStatus("Checking recent update history...");
            view.AppendLog("Checking recent update history...");
            await Task.Delay(1);
            string detectedLabel = _detector.LogAndDescribeState(snapshot);

            _results.BindStep1Status(view, snapshot);
            view.InvokeOnUi(() =>
            {
                view.BuildRepairChecklist();
                view.HideProgressPanels();
            });

            view.SetScanStatus("Running diagnostic analysis...");
            view.AppendLog("Running diagnostic analysis...");
            await Task.Delay(1);

            DiagnosisResult? diagnosis = null;
            try
            {
                diagnosis = await Task.Run(() => _analyzer.Analyze(snapshot));
                view.Diagnosis = diagnosis;
            }
            catch (Exception diagEx)
            {
                _log.Warn($"Diagnosis skipped: {diagEx.Message}");
            }

            _results.BindAll(view, snapshot, diagnosis, detectedLabel);

            ScanSessionStore.Save(snapshot, diagnosis, detectedLabel);

            view.AppendLog("Safe scan complete.");
            _log.Section("Scan complete");

            view.ScanState = ScanState.Completed;
            if (view.IsAdmin) view.SetStartRepairEnabled(true);
            view.NavigateToStep(2);
        }
        catch (OperationCanceledException)
        {
            view.AppendLog("Scan cancelled.");
            view.ScanState = ScanState.NotStarted;
        }
        catch (Exception ex)
        {
            _log.Error($"Scan failed: {ex.Message}");
            view.AppendLog($"Scan error: {ex.Message}");
            view.ScanState = ScanState.Failed;
        }
        finally
        {
            if (view.CurrentStep == 1) view.ApplyScanStateUI();
        }
    }
}
