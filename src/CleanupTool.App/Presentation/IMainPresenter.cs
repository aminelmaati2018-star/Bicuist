namespace CleanupTool.Presentation;

internal interface IMainPresenter
{
    Task RunScanAsync();
    Task StartRepairAsync();
    void CancelScan();
    void CancelRepair();
    void RestartAsAdmin();
    bool ConfirmExit();
    bool ConfirmFormClosing();
}
