using CleanupTool.Models;

namespace CleanupTool.Abstractions;

/// <summary>Read-only system snapshot collection.</summary>
public interface ISystemInfoService
{
    SystemSnapshot BuildSnapshot();
}
