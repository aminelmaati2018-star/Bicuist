namespace CleanupTool.Abstractions;

/// <summary>Controlled stop/start of Windows Update-related services.</summary>
public interface IServiceManager
{
    Dictionary<string, bool> StopUpdateServices(bool dryRun);
    Dictionary<string, bool> StartUpdateServices(bool dryRun);
}
