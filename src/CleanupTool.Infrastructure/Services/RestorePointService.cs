using CleanupTool.Abstractions;
using CleanupTool.Configuration;
using Microsoft.Extensions.Options;

namespace CleanupTool.Services;

/// <summary>
/// Creates a Windows System Restore point before repair begins.
/// </summary>
public sealed class RestorePointService : IRestorePointService
{
    private readonly ILogService _log;
    private readonly ICommandRunner _runner;
    private readonly ApplicationOptions _options;

    public RestorePointService(
        ILogService log,
        ICommandRunner runner,
        IOptions<ApplicationOptions> options)
    {
        _log = log;
        _runner = runner;
        _options = options.Value;
    }

    public bool TryCreateRestorePoint(bool dryRun)
    {
        _log.Section("Create restore point");
        string description = _options.RestorePointDescription;

        if (dryRun)
        {
            _log.Info($"[DRY RUN] Would create restore point: '{description}'");
            _log.Info($"[DRY RUN] PowerShell command: Checkpoint-Computer -Description \"{description}\" -RestorePointType \"MODIFY_SETTINGS\"");
            return true;
        }

        _log.Info($"Creating system restore point: '{description}'");
        _log.Info($"PowerShell: Checkpoint-Computer -Description \"{description}\" -RestorePointType \"MODIFY_SETTINGS\"");

        var result = _runner.RunPowerShell(
            $"Checkpoint-Computer -Description '{description}' -RestorePointType 'MODIFY_SETTINGS'",
            timeoutSeconds: _options.RestorePointTimeoutSeconds);

        if (result.Success)
        {
            _log.Info("Restore point created successfully.");
            return true;
        }

        _log.Warn("Restore point creation did not complete successfully.");
        _log.Warn($"Exit code: {result.ExitCode}");
        if (!string.IsNullOrWhiteSpace(result.StdErr))
            _log.Warn($"Error detail: {result.StdErr.Trim()}");

        _log.Info("NOTE: Windows may limit restore point creation frequency (once per 24 hours).");
        _log.Info("The repair can continue without a restore point — user will be asked to confirm.");

        return false;
    }
}
