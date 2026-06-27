namespace CleanupTool.Abstractions;

/// <summary>System Restore point creation before repair.</summary>
public interface IRestorePointService
{
    bool TryCreateRestorePoint(bool dryRun);
}
