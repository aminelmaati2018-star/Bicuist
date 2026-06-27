using CleanupTool.Models;
using CleanupTool.UI;

namespace CleanupTool.Presentation;

/// <summary>Populates Step 2 cards and hidden diagnosis labels from scan/diagnosis data.</summary>
internal sealed class ResultsStepController
{
    internal void BindStep1Status(IMainView view, SystemSnapshot snap)
    {
        view.InvokeOnUi(() => view.BindStep1Status(snap));
    }

    internal void BindAll(IMainView view, SystemSnapshot snap, DiagnosisResult? diag, string detectedLabel)
    {
        view.InvokeOnUi(() =>
        {
            view.BindSystemSummary(snap);
            view.BindDetectedIssue(snap, detectedLabel);
            view.BindStep2Results(snap, diag, detectedLabel);
            if (diag != null)
            {
                view.BindDiagnosisPanel(diag);
                view.ShowConditionalWarning(diag);
            }
            else
            {
                view.ShowConditionalWarning(null);
            }
        });
    }
}
