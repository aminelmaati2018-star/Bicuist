namespace CleanupTool.Abstractions;

/// <summary>Outcome of an external command executed by <see cref="ICommandRunner"/>.</summary>
public sealed record CommandResult(
    int ExitCode,
    string StdOut,
    string StdErr,
    bool TimedOut)
{
    public bool Success => ExitCode == 0 && !TimedOut;

    public string CombinedOutput => string.IsNullOrWhiteSpace(StdErr)
        ? StdOut
        : StdOut + "\n[STDERR]\n" + StdErr;
}
