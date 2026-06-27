namespace CleanupTool.Abstractions;

/// <summary>Administrator privilege detection and UAC elevation.</summary>
public interface IAdminService
{
    bool IsRunningAsAdmin();
    bool RestartAsAdmin();
}
