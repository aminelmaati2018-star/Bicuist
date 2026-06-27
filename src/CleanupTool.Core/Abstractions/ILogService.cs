namespace CleanupTool.Abstractions;

/// <summary>Session logging to UI callbacks and local disk.</summary>
public interface ILogService
{
    event Action<string>? OnLogLine;

    string LogFilePath { get; }

    void BeginSession(bool isDryRun);
    void EndSession();
    void Info(string message);
    void Warn(string message);
    void Error(string message);
    void StepStatus(string stepName, string status);
    void CommandOutput(string output);
    void Section(string title);
    void OpenLogFolder();
}
