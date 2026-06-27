using CleanupTool.Models;

namespace CleanupTool.Presentation;

internal interface IMainView
{
    bool IsDryRun { get; }
    bool IsAdmin { get; }
    bool RepairRunning { get; set; }
    int CurrentStep { get; }
    ScanState ScanState { get; set; }

    SystemSnapshot? Snapshot { get; set; }
    DiagnosisResult? Diagnosis { get; set; }
    List<RepairStep>? RepairSteps { get; set; }

    void InvokeOnUi(Action action);
    Task InvokeOnUiAsync(Func<Task> action);
    bool ShowYesNo(string message, string title);
    bool ShowOkCancel(string message, string title);
    void ShowInfo(string message, string title);
    void ShowError(string message, string title);

    void AppendLog(string line);
    void NavigateToStep(int step);
    void ApplyScanStateUI();
    void SetScanStatus(string text);
    void SetControlsEnabled(bool enabled);

    void BindStep1Status(SystemSnapshot snap);
    void BindSystemSummary(SystemSnapshot snap);
    void BindDetectedIssue(SystemSnapshot snap, string label);
    void BindStep2Results(SystemSnapshot snap, DiagnosisResult? diag, string detectedLabel);
    void BindDiagnosisPanel(DiagnosisResult diagnosis);
    void ShowConditionalWarning(DiagnosisResult? diagnosis);

    void BuildRepairChecklist();
    void UpdateRepairStep(RepairStep step);
    void ClearRepairChecklist();
    void ResetProgressPanel();
    void UpdateProgressPanel(RepairStep step);
    void ShowPostRepairResult(RepairResult result);
    void ShowFinalResult(RepairResult result);

    void SetRepairCancelVisible(bool visible);
    void SetStartRepairEnabled(bool enabled);
    void HideProgressPanels();
}
