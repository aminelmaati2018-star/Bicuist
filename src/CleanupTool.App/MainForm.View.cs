using CleanupTool.Models;
using CleanupTool.Presentation;
using CleanupTool.UI;

namespace CleanupTool;
public partial class MainForm : IMainView
{
    void IMainView.AppendLog(string text) => AppendLog(text);
    void IMainView.NavigateToStep(int step) => NavigateToStep(step);
    void IMainView.ApplyScanStateUI() => ApplyScanStateUI();

    bool IMainView.IsDryRun => chkDryRun.Checked;
    bool IMainView.IsAdmin => _isAdmin;
    bool IMainView.RepairRunning { get => _repairRunning; set => _repairRunning = value; }
    int IMainView.CurrentStep => _currentStep;
    ScanState IMainView.ScanState { get => _scanState; set => _scanState = value; }
    SystemSnapshot? IMainView.Snapshot { get => _snapshot; set => _snapshot = value; }
    DiagnosisResult? IMainView.Diagnosis { get => _diagnosis; set => _diagnosis = value; }
    List<RepairStep>? IMainView.RepairSteps { get => _repairSteps; set => _repairSteps = value; }

    void IMainView.InvokeOnUi(Action action)
    {
        if (InvokeRequired) Invoke(action);
        else action();
    }

    async Task IMainView.InvokeOnUiAsync(Func<Task> action)
    {
        if (InvokeRequired) await Invoke(action);
        else await action();
    }

    bool IMainView.ShowYesNo(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;

    bool IMainView.ShowOkCancel(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK;

    void IMainView.ShowInfo(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    void IMainView.ShowError(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

    void IMainView.SetScanStatus(string text) => lblScanStatus.Text = text;
    void IMainView.SetStartRepairEnabled(bool enabled) => btnStartRepair.Enabled = enabled;
    void IMainView.SetRepairCancelVisible(bool visible) => btnCancelRepair.Visible = visible;

    void IMainView.HideProgressPanels()
    {
        _pnlProgress.Visible = false;
        _pnlPostRepair.Visible = false;
    }

    void IMainView.BindStep1Status(SystemSnapshot snap)
    {
        lblS1BootVal.Text = snap.LastBootTime.ToString("yyyy-MM-dd HH:mm");
        lblS1BootVal.ForeColor = DT.TextPrimary;
        lblS1DiskVal.Text = snap.FreeDiskSpaceDisplay;
        lblS1DiskVal.ForeColor = DT.TextPrimary;
        lblS1WUVal.Text = snap.WuauservStatus;
        lblS1WUVal.ForeColor = snap.WuauservStatus.Equals("Running", StringComparison.OrdinalIgnoreCase)
            ? DT.SuccessGreen : DT.DangerRed;
    }

    void IMainView.BindSystemSummary(SystemSnapshot snap)
    {
        SetSummaryRow(lblWinVersionVal, snap.WindowsVersion);
        SetSummaryRow(lblOsBuildVal, snap.OsBuild);
        SetSummaryRow(lblArchVal, snap.Architecture);
        SetSummaryRow(lblAdminVal, snap.IsAdmin ? "Yes" : "No",
            snap.IsAdmin ? DT.SuccessGreen : DT.DangerRed);
        SetSummaryRow(lblLastBootVal, snap.LastBootTime.ToString("yyyy-MM-dd HH:mm"));
        SetSummaryRow(lblDiskSpaceVal, snap.FreeDiskSpaceDisplay);
        SetSummaryRow(lblWuauservVal, snap.WuauservStatus, SvcColor(snap.WuauservStatus));
        SetSummaryRow(lblBitsVal, snap.BitsStatus, SvcColor(snap.BitsStatus));

        string rebootState = "None detected";
        Color rebootColor = DT.TextMuted;
        if (snap.RebootRequiredKeyExists || snap.RebootPendingKeyExists)
        {
            rebootState = "Pending reboot / update state detected";
            rebootColor = DT.DangerRed;
        }
        SetSummaryRow(lblPendingRebootVal, rebootState, rebootColor);

        if (snap.LatestFailedUpdate != null)
        {
            string kb = string.IsNullOrEmpty(snap.LatestFailedUpdate.KbArticleId)
                ? "(KB not identified)" : $"KB{snap.LatestFailedUpdate.KbArticleId}";
            SetSummaryRow(lblFailedUpdateVal, $"{kb} - {snap.LatestFailedUpdate.Date:yyyy-MM-dd}", DT.DangerRed);
        }
        else SetSummaryRow(lblFailedUpdateVal, "None found", DT.TextMuted);
    }

    void IMainView.BindDetectedIssue(SystemSnapshot snap, string label)
    {
        if (!string.IsNullOrEmpty(snap.MatchedKnownIssueKb))
        {
            lblDetectedIssue.Text = $"Known affected update detected: {snap.MatchedKnownIssueKb}";
            lblDetectedIssue.ForeColor = DT.DangerRed;
            return;
        }
        lblDetectedIssue.Text = label;
        lblDetectedIssue.ForeColor = DT.PrimaryBlue;
        lblRepairRecommended.Text = snap.RepairRecommended
            ? "Repair recommended"
            : "No strong indicators of stuck update state found.";
    }

    void IMainView.BindStep2Results(SystemSnapshot snap, DiagnosisResult? diag, string detectedLabel)
    {
        if (!string.IsNullOrEmpty(snap.MatchedKnownIssueKb))
        {
            lblCard1Body.Text = $"Known affected update detected: {snap.MatchedKnownIssueKb}";
            lblCard1Body.ForeColor = DT.DangerRed;
            lblCard1Sub.Text = "A known problematic Windows update was found on this system.";
        }
        else
        {
            lblCard1Body.Text = string.IsNullOrEmpty(detectedLabel) || detectedLabel == "No stuck update state detected yet"
                ? "No obvious stuck update state detected."
                : detectedLabel;
            lblCard1Body.ForeColor = snap.RepairRecommended ? DT.PrimaryBlue : DT.TextSecondary;
            lblCard1Sub.Text = snap.RepairRecommended
                ? "Windows Update temporary or cache state may be stuck or incomplete."
                : "Scan did not find definitive stuck update indicators.";
        }

        if (diag != null)
        {
            string meaning = diag.Findings.Count > 0
                ? diag.SummaryForDisplay()
                : "Windows Update state appears normal based on the evidence scanned.";
            lblCard2Body.Text = meaning.Length > 200 ? meaning[..200] + "..." : meaning;
        }
        else
        {
            lblCard2Body.Text = snap.RepairRecommended
                ? "Windows Update may be failing because of corrupted or pending update data. Cleaning and resetting update components can allow Windows to update normally again."
                : "No significant Windows Update issues were detected during this scan.";
        }
        lblCard2Body.ForeColor = DT.TextPrimary;

        if (diag != null)
        {
            lblCard3Conf.Text = diag.Confidence.ToString();
            lblCard3Conf.ForeColor = diag.Confidence switch
            {
                DiagnosisConfidence.High => DT.SuccessGreen,
                DiagnosisConfidence.Medium => DT.WarningAmber,
                _ => DT.TextMuted
            };
            lblCard3Sub.Text = diag.Confidence == DiagnosisConfidence.High
                ? "Strong indicators of a stuck update loop were found."
                : diag.Confidence == DiagnosisConfidence.Medium
                    ? "Some indicators found. This is a common cause but other issues could be involved."
                    : "Scan found limited indicators. Run repair only if Windows Update is actively failing.";
        }
        else
        {
            lblCard3Conf.Text = "—";
            lblCard3Conf.ForeColor = DT.TextMuted;
            lblCard3Sub.Text = "Diagnosis not available.";
        }

        if (!_isAdmin)
        {
            lblCard4Body.Text = "Open as administrator first, then run repair from Step 3.";
            lblCard4Body.ForeColor = DT.DangerRed;
        }
        else if (snap.RepairRecommended)
        {
            lblCard4Body.Text = "Continue to repair — Bicuist will safely reset Windows Update components.";
            lblCard4Body.ForeColor = DT.SuccessGreen;
        }
        else
        {
            lblCard4Body.Text = "Repair may still help if Windows Update is actively failing. Review and continue.";
            lblCard4Body.ForeColor = DT.TextSecondary;
        }
    }

    void IMainView.BindDiagnosisPanel(DiagnosisResult diagnosis)
    {
        var pf = diagnosis.Findings.FirstOrDefault();
        if (diagnosis.KnownIssueDetected && !string.IsNullOrEmpty(diagnosis.DetectedKnownIssueKb))
        {
            _lblDiagCause.Text = $"Known affected update detected: {diagnosis.DetectedKnownIssueKb}";
            _lblDiagCause.ForeColor = DT.DangerRed;
        }
        else
        {
            _lblDiagCause.Text = $"Main finding:  {diagnosis.SummaryForDisplay()}";
            _lblDiagCause.ForeColor = DT.TextPrimary;
        }
        _lblDiagConfidence.Text = $"Confidence: {diagnosis.Confidence}";
        if (diagnosis.OverallWarningLevel >= DiagnosisWarningLevel.Caution)
        {
            _lblDiagWarning.Text = DiagnosisWarningText.ForFinding(pf, diagnosis.OverallWarningLevel);
            _lblDiagWarning.Visible = true;
        }
        else _lblDiagWarning.Visible = false;

        var evidence = diagnosis.Findings.SelectMany(f => f.Evidence).Select(e => e.Description).Distinct().Take(3).ToList();
        _lblDiagEvidence.Text = evidence.Count > 0
            ? "Evidence:\r\n  " + string.Join("\r\n  ", evidence)
            : "No specific update-loop indicators found.";

        var steps = diagnosis.TopRecommendations.Take(4).Select(r => r.Action).ToList();
        _lblDiagSteps.Text = steps.Count > 0 ? "Action:\r\n  " + string.Join("\r\n  ", steps) : string.Empty;

        string toolText = pf?.WhatTheToolCanFix ?? string.Empty;
        _lblDiagToolCanFix.Text = string.IsNullOrEmpty(toolText) ? string.Empty : $"Can attempt: {toolText}";
        _lblDiagToolCanFix.Visible = !string.IsNullOrEmpty(toolText);

        string manualText = pf?.WhatNeedsManualOrOemFix ?? string.Empty;
        _lblDiagNeedsManual.Text = string.IsNullOrEmpty(manualText) ? string.Empty : $"Needs separate help: {manualText}";
        _lblDiagNeedsManual.Visible = !string.IsNullOrEmpty(manualText);

        _grpDiagnosis.Visible = false;
    }

    void IMainView.ShowConditionalWarning(DiagnosisResult? diagnosis)
    {
        if (diagnosis == null || diagnosis.OverallWarningLevel < DiagnosisWarningLevel.Caution)
        {
            pnlConditionalWarnings.Visible = false;
            return;
        }
        var primary = diagnosis.Findings.FirstOrDefault();
        lblConditionalWarningText.Text = DiagnosisWarningText.ForFinding(primary, diagnosis.OverallWarningLevel);
        pnlConditionalWarnings.Visible = true;
    }

    void IMainView.BuildRepairChecklist() => BuildChecklistUI();
    void IMainView.UpdateRepairStep(RepairStep step) => UpdateStepUI(step);
    void IMainView.ClearRepairChecklist() => ClearChecklist();
    void IMainView.ResetProgressPanel() => ResetProgressPanel();
    void IMainView.UpdateProgressPanel(RepairStep step) => UpdateProgressPanel(step);
    void IMainView.ShowPostRepairResult(RepairResult result) => ShowPostRepairChecklist(result);

    void IMainView.ShowFinalResult(RepairResult result)
    {
        string outcome = result.Outcome switch
        {
            RepairOutcome.Success => "Repair steps completed",
            RepairOutcome.PartialSuccess => "Repair completed with warnings",
            RepairOutcome.Failed => "Repair failed",
            _ => "Repair finished"
        };
        string title = $"{AppInfo.AppName} - {outcome}";
        if (result.WasDryRun) title += " (DRY RUN)";
        string msg = result.SummaryMessage;
        if (!string.IsNullOrEmpty(result.LogFilePath)) msg += $"\n\nLog saved to:\n{result.LogFilePath}";
        if (result.WasDryRun) msg = "[DRY RUN] " + msg + "\n\nNo system changes were made.";
        MessageBox.Show(msg, title, MessageBoxButtons.OK,
            result.Outcome == RepairOutcome.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    void IMainView.SetControlsEnabled(bool enabled)
    {
        btnScan.Enabled = enabled && _scanState != ScanState.Scanning;
        btnScanAgain.Enabled = enabled;
        btnViewResults.Enabled = enabled;
        btnStartRepair.Enabled = enabled && _isAdmin && _scanState == ScanState.Completed;
        btnStep2Back.Enabled = enabled;
        btnStep2Continue.Enabled = enabled;
        btnStep3Back.Enabled = enabled;
        chkDryRun.Enabled = enabled && _scanState != ScanState.Scanning;
    }

    private static void SetSummaryRow(Label label, string text, Color? color = null)
    {
        label.Text = text;
        if (color.HasValue) label.ForeColor = color.Value;
    }

    private static Color SvcColor(string s) => s.ToLowerInvariant() switch
    {
        "running" => DT.SuccessGreen, "stopped" => DT.DangerRed,
        "not found" => DT.TextMuted, _ => DT.TextSecondary
    };
}
