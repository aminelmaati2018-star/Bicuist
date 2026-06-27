using System.Diagnostics;
using System.Security.Principal;
using CleanupTool.Abstractions;

namespace CleanupTool.Services;

/// <summary>
/// Handles administrator privilege detection and UAC elevation.
/// </summary>
public sealed class AdminService : IAdminService
{
    /// <inheritdoc />
    public bool IsRunningAsAdmin()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    /// <inheritdoc />
    public bool RestartAsAdmin()
    {
        try
        {
            string? exePath = Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrEmpty(exePath))
                return false;

            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = true,
                Verb = "runas"
            };

            Process.Start(psi);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
