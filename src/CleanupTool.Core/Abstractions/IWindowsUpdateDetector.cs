using CleanupTool.Models;

namespace CleanupTool.Abstractions;

/// <summary>Interprets a system snapshot into Windows Update state labels.</summary>
public interface IWindowsUpdateDetector
{
    string LogAndDescribeState(SystemSnapshot snapshot);
}
