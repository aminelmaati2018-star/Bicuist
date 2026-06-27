using CleanupTool.Abstractions;
using CleanupTool.Configuration;
using Microsoft.Extensions.Options;
using System.ServiceProcess;

namespace CleanupTool.Services;

/// <summary>
/// Safely stops and starts Windows services required for Windows Update repair.
/// </summary>
public sealed class ServiceManager : IServiceManager
{
    private readonly ILogService _log;
    private readonly ApplicationOptions _options;

    public static readonly string[] UpdateServices =
    {
        "wuauserv",
        "bits",
        "cryptsvc",
        "msiserver"
    };

    public static readonly string[] RestartOrder =
    {
        "cryptsvc",
        "bits",
        "wuauserv",
        "msiserver"
    };

    public ServiceManager(ILogService log, IOptions<ApplicationOptions> options)
    {
        _log = log;
        _options = options.Value;
    }

    /// <summary>
    /// Stops all Windows Update-related services.
    /// If a service is already stopped, that is logged and considered success.
    /// Dry-run mode logs what would happen without making changes.
    /// </summary>
    public Dictionary<string, bool> StopUpdateServices(bool dryRun)
    {
        _log.Section("Stop Windows Update services");
        var results = new Dictionary<string, bool>();

        foreach (var name in UpdateServices)
        {
            results[name] = StopService(name, dryRun);
        }

        return results;
    }

    /// <summary>
    /// Starts Windows Update-related services in the correct dependency order.
    /// Dry-run mode logs what would happen without making changes.
    /// </summary>
    public Dictionary<string, bool> StartUpdateServices(bool dryRun)
    {
        _log.Section("Restart Windows Update services");
        var results = new Dictionary<string, bool>();

        foreach (var name in RestartOrder)
        {
            results[name] = StartService(name, dryRun);
        }

        return results;
    }

    // ── Internal ──────────────────────────────────────────────────────────────

    private bool StopService(string serviceName, bool dryRun)
    {
        try
        {
            using var svc = new ServiceController(serviceName);

            if (dryRun)
            {
                _log.Info($"[DRY RUN] Would stop service: {serviceName} (current: {SafeGetStatus(svc)})");
                return true;
            }

            var status = SafeGetStatus(svc);

            if (status == ServiceControllerStatus.Stopped.ToString())
            {
                _log.Info($"Service {serviceName}: already stopped");
                return true;
            }

            _log.Info($"Stopping service: {serviceName} (current: {status})");
            svc.Stop();
            svc.WaitForStatus(ServiceControllerStatus.Stopped,
                TimeSpan.FromSeconds(_options.ServiceStopTimeoutSeconds));

            _log.Info($"Service {serviceName}: stopped successfully");
            return true;
        }
        catch (Exception ex)
        {
            _log.Error($"Failed to stop service {serviceName}: {ex.Message}");
            return false;
        }
    }

    private bool StartService(string serviceName, bool dryRun)
    {
        try
        {
            using var svc = new ServiceController(serviceName);

            if (dryRun)
            {
                _log.Info($"[DRY RUN] Would start service: {serviceName}");
                return true;
            }

            var status = SafeGetStatus(svc);

            if (status == ServiceControllerStatus.Running.ToString())
            {
                _log.Info($"Service {serviceName}: already running");
                return true;
            }

            _log.Info($"Starting service: {serviceName}");
            svc.Start();
            svc.WaitForStatus(ServiceControllerStatus.Running,
                TimeSpan.FromSeconds(_options.ServiceStartTimeoutSeconds));

            _log.Info($"Service {serviceName}: started successfully");
            return true;
        }
        catch (Exception ex)
        {
            _log.Error($"Failed to start service {serviceName}: {ex.Message}");
            return false;
        }
    }

    private static string SafeGetStatus(ServiceController svc)
    {
        try { return svc.Status.ToString(); }
        catch { return "Unknown"; }
    }
}