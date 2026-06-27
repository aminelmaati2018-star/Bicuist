using System.Diagnostics;
using System.Text;
using CleanupTool.Abstractions;

namespace CleanupTool.Services;

/// <summary>
/// Runs shell commands (cmd.exe or powershell.exe) and captures stdout + stderr.
/// All commands are explicitly specified by the caller — no hidden or dynamic command injection.
/// </summary>
public sealed class CommandRunner : ICommandRunner
{
    private readonly ILogService _log;

    public CommandRunner(ILogService log)
    {
        _log = log;
    }

    public CommandResult Run(
        string command,
        int timeoutSeconds = 300,
        Action<string>? onOutput = null,
        CancellationToken ct = default)
    {
        _log.Info($"Running: {command}");

        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c \"{command}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        return ExecuteProcess(psi, command, timeoutSeconds, onOutput, ct);
    }

    public CommandResult RunPowerShell(
        string script,
        int timeoutSeconds = 120,
        Action<string>? onOutput = null,
        CancellationToken ct = default)
    {
        _log.Info($"Running PowerShell: {script}");

        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NonInteractive -NoProfile -ExecutionPolicy Bypass -Command \"{script.Replace("\"", "\\\"")}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        return ExecuteProcess(psi, script, timeoutSeconds, onOutput, ct);
    }

    private CommandResult ExecuteProcess(
        ProcessStartInfo psi,
        string label,
        int timeoutSeconds,
        Action<string>? onOutput,
        CancellationToken ct = default)
    {
        var stdOutBuilder = new StringBuilder();
        var stdErrBuilder = new StringBuilder();

        try
        {
            using var process = new Process { StartInfo = psi };

            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data is null) return;
                stdOutBuilder.AppendLine(e.Data);
                onOutput?.Invoke(e.Data);
                _log.CommandOutput(e.Data);
            };

            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data is null) return;
                stdErrBuilder.AppendLine(e.Data);
                _log.CommandOutput("[STDERR] " + e.Data);
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            var deadlineMs = Environment.TickCount64 + (long)timeoutSeconds * 1000;
            bool finished = false;

            while (!finished && Environment.TickCount64 < deadlineMs)
            {
                if (ct.IsCancellationRequested)
                {
                    _log.Warn($"Command cancelled by user (killing process): {label}");
                    try { process.Kill(entireProcessTree: true); } catch { }
                    return new CommandResult(-1, stdOutBuilder.ToString(), "[Cancelled by user]", TimedOut: false);
                }
                finished = process.WaitForExit(500);
            }

            if (!finished)
            {
                _log.Warn($"Command timed out after {timeoutSeconds}s: {label}");
                try { process.Kill(entireProcessTree: true); } catch { }
                return new CommandResult(-1, stdOutBuilder.ToString(), stdErrBuilder.ToString(), TimedOut: true);
            }

            int exitCode = process.ExitCode;
            if (exitCode != 0)
                _log.Warn($"Command exited with code {exitCode}: {label}");
            else
                _log.Info($"Command completed successfully (exit 0): {label}");

            return new CommandResult(exitCode, stdOutBuilder.ToString(), stdErrBuilder.ToString(), TimedOut: false);
        }
        catch (Exception ex)
        {
            _log.Error($"Failed to run command [{label}]: {ex.Message}");
            return new CommandResult(-1, stdOutBuilder.ToString(), ex.Message, TimedOut: false);
        }
    }
}
