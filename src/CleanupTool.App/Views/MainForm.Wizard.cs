using CleanupTool.UI;

namespace CleanupTool;

/// <summary>Wizard navigation and Step 1 scan-state rendering.</summary>
public partial class MainForm
{
    private void ApplyAdminState()
    {
        if (_isAdmin)
        {
            lblS1AdminVal.Text = "Yes — running as administrator";
            lblS1AdminVal.ForeColor = DT.SuccessGreen;
            outerTbl.RowStyles[2] = new RowStyle(SizeType.Absolute, 0f);
            btnStartRepair.Enabled = false;
            btnRestartAsAdmin.Visible = false;
        }
        else
        {
            lblS1AdminVal.Text = "No — repair will require administrator";
            lblS1AdminVal.ForeColor = DT.DangerRed;
            outerTbl.RowStyles[2] = new RowStyle(SizeType.Absolute, DT.BannerH);
            btnStartRepair.Enabled = false;
            btnRestartAsAdmin.Visible = true;
        }
        outerTbl.PerformLayout();
    }

    internal void NavigateToStep(int step, bool allowDuringInit = false)
    {
        if (!_ready && !allowDuringInit) return;
        // Auto-collapse technical log on step change to prevent card clipping
        if (outerTbl.RowStyles[5].Height > 0)
        {
            outerTbl.RowStyles[5] = new RowStyle(SizeType.Absolute, 0f);
            lblLogToggle.Text = "  Technical log   [click to expand]";
            outerTbl.PerformLayout();
        }

        _currentStep = step;
        pnlStep1.Visible = step == 1;
        pnlStep2.Visible = step == 2;
        pnlStep3.Visible = step == 3;
        pnlStep4.Visible = step == 4;
        pnlStep5.Visible = step == 5;

        if (step == 1) ApplyScanStateUI();
        UpdateWizardStepBar(step);
    }

    private void ApplyScanStateUI()
    {
        bool notScanning = _scanState != ScanState.Scanning;

        switch (_scanState)
        {
            case ScanState.NotStarted:
                lblS1Title.Text = "Start with a safe scan";
                lblS1Sub.Text = "This checks Windows Update state without changing your PC.";
                pnlScanningState.Visible = false;
                pnlS1StatusGrid.Visible = true;
                pbScanProgress.Style = ProgressBarStyle.Continuous;
                pbScanProgress.Value = 0;
                btnScan.Text = "Start safe scan";
                btnScan.Enabled = true;
                btnScan.Visible = true;
                btnViewResults.Visible = false;
                btnScanAgain.Visible = false;
                chkDryRun.Enabled = true;
                break;

            case ScanState.Scanning:
                lblS1Title.Text = "Scanning...";
                lblS1Sub.Text = "This is read-only. No changes are being made.";
                pnlScanningState.Visible = true;
                pnlS1StatusGrid.Visible = false;
                pbScanProgress.Style = ProgressBarStyle.Marquee;
                btnScan.Text = "Scanning...";
                btnScan.Enabled = false;
                btnScan.Visible = true;
                btnViewResults.Visible = false;
                btnScanAgain.Visible = false;
                chkDryRun.Enabled = false;
                break;

            case ScanState.Completed:
                lblS1Title.Text = "Scan completed";
                lblS1Sub.Text = "Your scan results are ready. Click 'View results' or 'Scan again'.";
                pnlScanningState.Visible = false;
                pnlS1StatusGrid.Visible = true;
                pbScanProgress.Style = ProgressBarStyle.Continuous;
                pbScanProgress.Value = 0;
                btnScan.Visible = false;
                btnViewResults.Visible = true;
                btnScanAgain.Visible = true;
                chkDryRun.Enabled = true;
                break;

            case ScanState.Failed:
                lblS1Title.Text = "Scan could not complete";
                lblS1Sub.Text = "No repair was started. You can try again or open the log folder.";
                pnlScanningState.Visible = false;
                pnlS1StatusGrid.Visible = true;
                pbScanProgress.Style = ProgressBarStyle.Continuous;
                pbScanProgress.Value = 0;
                btnScan.Text = "Try scan again";
                btnScan.Enabled = true;
                btnScan.Visible = true;
                btnViewResults.Visible = false;
                btnScanAgain.Visible = false;
                chkDryRun.Enabled = true;
                break;
        }

        btnOpenLog.Enabled = notScanning;
    }

    private void UpdateWizardStepBar(int activeStep)
    {
        var badges = new[] { pnlStepCell1, pnlStepCell2, pnlStepCell3, pnlStepCell4, pnlStepCell5 };
        var nums = new[] { lblStepNum1, lblStepNum2, lblStepNum3, lblStepNum4, lblStepNum5 };
        var labels = new[] { lblStep1, lblStep2, lblStep3, lblStep4, lblStep5 };

        for (int i = 0; i < 5; i++)
        {
            bool completed = i < activeStep - 1;
            bool active = i == activeStep - 1;
            Color bgColor = completed ? DT.SuccessGreen : active ? DT.PrimaryBlue : DT.Border;
            Color numColor = (completed || active) ? Color.White : DT.TextSecondary;
            badges[i].BackColor = bgColor;
            nums[i].ForeColor = numColor;
            labels[i].ForeColor = active ? DT.PrimaryBlue : DT.TextSecondary;
            labels[i].Font = new Font("Segoe UI", DT.FStepLabel, active ? FontStyle.Bold : FontStyle.Regular);
        }
    }

    private void LogToggle_Click(object? sender, EventArgs e)
    {
        bool nowVisible = !(outerTbl.RowStyles[5].Height > 0);
        outerTbl.RowStyles[5] = new RowStyle(SizeType.Absolute, nowVisible ? DT.LogExpH : 0f);
        outerTbl.PerformLayout();
        lblLogToggle.Text = nowVisible
            ? "  Technical log   [click to collapse]"
            : "  Technical log   [click to expand]";
    }
}
