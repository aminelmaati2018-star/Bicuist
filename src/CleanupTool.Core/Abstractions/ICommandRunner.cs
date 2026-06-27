namespace CleanupTool.Abstractions;

/// <summary>Executes documented Windows shell commands with captured output.</summary>
public interface ICommandRunner
{
    CommandResult Run(
        string command,
        int timeoutSeconds = 300,
        Action<string>? onOutput = null,
        CancellationToken ct = default);

    CommandResult RunPowerShell(
        string script,
        int timeoutSeconds = 300,
        Action<string>? onOutput = null,
        CancellationToken ct = default);
}
