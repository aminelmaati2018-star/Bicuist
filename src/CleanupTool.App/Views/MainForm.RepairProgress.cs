using CleanupTool.Models;
using CleanupTool.UI;

namespace CleanupTool;

/// <summary>Repair checklist and Step 4/5 progress panels.</summary>
public partial class MainForm
{
    private void BuildChecklistUI()
    {
        _repairSteps =
        [
            new RepairStep { Name = "Create restore point", Status = StepStatus.Pending },
            new RepairStep { Name = "Stop Windows Update services", Status = StepStatus.Pending },
            new RepairStep { Name = "Clear broken Windows Update temporary state", Status = StepStatus.Pending },
            new RepairStep { Name = "Reset BITS jobs", Status = StepStatus.Pending },
            new RepairStep { Name = "Restart Windows Update services", Status = StepStatus.Pending },
            new RepairStep { Name = "Run DISM health restore", Status = StepStatus.Pending },
            new RepairStep { Name = "Run SFC system file check", Status = StepStatus.Pending },
            new RepairStep { Name = "Generate repair log", Status = StepStatus.Pending }
        ];
        UpdateChecklistPanel();
    }

    private void UpdateStepUI(RepairStep updatedStep)
    {
        if (_repairSteps == null) return;
        var local = _repairSteps.FirstOrDefault(s => s.Name == updatedStep.Name);
        if (local != null) { local.Status = updatedStep.Status; local.ErrorDetail = updatedStep.ErrorDetail; }
        UpdateChecklistPanel();
    }

    private void UpdateChecklistPanel()
    {
        if (_repairSteps == null) return;
        panelChecklist.SuspendLayout();
        foreach (Control c in panelChecklist.Controls.OfType<Panel>().ToList())
            if (c.Tag is string t && t == "step") panelChecklist.Controls.Remove(c);
        int y = DT.Sp4;
        foreach (var step in _repairSteps)
        {
            var row = CreateStepRow(step);
            row.Top = y;
            panelChecklist.Controls.Add(row);
            y += row.Height + DT.Sp4;
        }
        panelChecklist.ResumeLayout();
    }

    private Panel CreateStepRow(RepairStep step)
    {
        var row = new Panel
        {
            Width = panelChecklist.ClientSize.Width - 20, Height = 28,
            Tag = "step", BackColor = Color.Transparent
        };
        row.Controls.Add(new Label
        {
            Text = StepSymbol(step.Status), ForeColor = StepColor(step.Status),
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            AutoSize = false, Width = 28, Height = 24,
            TextAlign = ContentAlignment.MiddleCenter, Left = 0, Top = 2
        });
        row.Controls.Add(new Label
        {
            Text = step.Name,
            ForeColor = step.Status == StepStatus.Failed ? DT.DangerRed : DT.TextPrimary,
            Font = new Font("Segoe UI", 9.5f),
            AutoSize = false, Width = 320, Height = 24,
            TextAlign = ContentAlignment.MiddleLeft, Left = 32, Top = 2
        });
        row.Controls.Add(new Label
        {
            Text = step.Status + (string.IsNullOrEmpty(step.ErrorDetail) ? "" : $" — {step.ErrorDetail}"),
            ForeColor = StepColor(step.Status),
            Font = new Font("Segoe UI", 8.5f),
            AutoSize = false, Width = 280, Height = 24,
            TextAlign = ContentAlignment.MiddleLeft, Left = 358, Top = 2
        });
        return row;
    }

    private static string StepSymbol(StepStatus s) => s switch
    {
        StepStatus.Pending => "o", StepStatus.Running => ">", StepStatus.Completed => "v",
        StepStatus.Failed => "x", StepStatus.Skipped => "-", _ => "?"
    };

    private static Color StepColor(StepStatus s) => s switch
    {
        StepStatus.Pending => DT.TextMuted, StepStatus.Running => DT.PrimaryBlue,
        StepStatus.Completed => DT.SuccessGreen, StepStatus.Failed => DT.DangerRed,
        StepStatus.Skipped => DT.TextSecondary, _ => DT.TextPrimary
    };

    private void ResetProgressPanel()
    {
        _progressBar.Value = 0;
        _lblStepCounter.Text = "Step 0 of 8";
        _lblCurrentStep.Text = "Preparing repair...";
        _pnlProgress.Visible = true;
    }

    private void UpdateProgressPanel(RepairStep step)
    {
        if (_repairSteps == null) return;
        int done = _repairSteps.Count(s => s.Status is StepStatus.Completed or StepStatus.Failed or StepStatus.Skipped);
        int total = _repairSteps.Count;
        _progressBar.Value = Math.Min(done, total);
        _lblStepCounter.Text = $"Step {done} of {total}";
        bool slow = step.Name.Contains("DISM", StringComparison.OrdinalIgnoreCase) ||
                    step.Name.Contains("SFC", StringComparison.OrdinalIgnoreCase);
        if (step.Status == StepStatus.Running)
        {
            _lblCurrentStep.Text = slow ? $"{step.Name} — Running (may take several minutes)" : $"{step.Name} — Running";
            _lblCurrentStep.ForeColor = DT.PrimaryBlue;
        }
        else if (step.Status == StepStatus.Completed)
        {
            _lblCurrentStep.Text = $"{step.Name} — Completed";
            _lblCurrentStep.ForeColor = DT.SuccessGreen;
        }
        else if (step.Status == StepStatus.Failed)
        {
            _lblCurrentStep.Text = $"{step.Name} — Failed (repair will continue)";
            _lblCurrentStep.ForeColor = DT.DangerRed;
        }
    }

    private void ShowPostRepairChecklist(RepairResult result)
    {
        (string text, Color color) = result.Outcome switch
        {
            RepairOutcome.Success => ("Repair steps completed. Restart your PC, then check Windows Update again.", DT.SuccessGreen),
            RepairOutcome.PartialSuccess => ("Some steps completed, but one or more steps failed. Review the log before restarting.", DT.WarningAmber),
            RepairOutcome.Failed => ("Repair could not complete safely. No further actions were taken. Review the log.", DT.DangerRed),
            RepairOutcome.Cancelled => ("Repair was cancelled. No further actions were taken.", DT.TextSecondary),
            _ => ("Repair finished. Review the log for details.", DT.TextSecondary)
        };
        if (result.WasDryRun) text = "[DRY RUN] " + text + " No real changes were made.";
        _lblPostRepairResult.Text = text;
        _lblPostRepairResult.ForeColor = color;
        _pnlPostRepair.Visible = true;
    }

    private void ClearChecklist()
    {
        panelChecklist.Controls.Clear();
        _repairSteps = null;
    }
}
