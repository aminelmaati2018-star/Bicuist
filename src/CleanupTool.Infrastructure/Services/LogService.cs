using System.Diagnostics;
using System.Text;
using CleanupTool.Abstractions;
using CleanupTool.Configuration;
using CleanupTool.Infrastructure.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CleanupTool.Services;

/// <summary>
/// Session logging facade — structured via <see cref="ILogger"/> and raw lines for UI/file.
/// </summary>
public sealed class LogService : ILogService
{
    private readonly ApplicationOptions _options;
    private readonly ILogger<LogService> _logger;
    private readonly SessionFileLoggerProvider _fileProvider;
    private string _logFilePath = string.Empty;

    public event Action<string>? OnLogLine;

    public LogService(
        IOptions<ApplicationOptions> options,
        ILogger<LogService> logger,
        SessionFileLoggerProvider fileProvider)
    {
        _options = options.Value;
        _logger = logger;
        _fileProvider = fileProvider;
        _fileProvider.LineWrittenHandler += line => OnLogLine?.Invoke(line);
    }

    public string LogFilePath => _logFilePath;

    public void BeginSession(bool isDryRun)
    {
        try
        {
            Directory.CreateDirectory(_options.LogDirectory);
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string suffix = isDryRun ? "_dryrun" : "";
            _logFilePath = Path.Combine(_options.LogDirectory, $"cleanup-{timestamp}{suffix}.log");
            _fileProvider.SessionFilePath = _logFilePath;

            WriteBanner(isDryRun);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Could not create log directory: {Message}", ex.Message);
        }
    }

    public void EndSession()
    {
        WriteRaw("");
        WriteRaw("========================================");
        WriteRaw($"Session ended: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        WriteRaw("========================================");
    }

    public void Info(string message) => _logger.LogInformation("{Message}", message);

    public void Warn(string message) => _logger.LogWarning("{Message}", message);

    public void Error(string message) => _logger.LogError("{Message}", message);

    public void StepStatus(string stepName, string status) =>
        WriteRaw($"[{DateTime.Now:HH:mm:ss}] [STEP ] [{status.ToUpper()}] {stepName}");

    public void CommandOutput(string output)
    {
        if (string.IsNullOrWhiteSpace(output)) return;
        foreach (var line in output.Split('\n'))
        {
            var trimmed = line.TrimEnd('\r');
            if (!string.IsNullOrWhiteSpace(trimmed))
                WriteRaw($"[{DateTime.Now:HH:mm:ss}] [CMD  ] {trimmed}");
        }
    }

    public void Section(string title)
    {
        WriteRaw("");
        WriteRaw($"--- {title} ---");
    }

    public void OpenLogFolder()
    {
        try
        {
            Directory.CreateDirectory(_options.LogDirectory);
            Process.Start("explorer.exe", _options.LogDirectory);
        }
        catch (Exception ex)
        {
            Error($"Could not open log folder: {ex.Message}");
        }
    }

    private void WriteBanner(bool isDryRun)
    {
        WriteRaw("========================================");
        WriteRaw($"{AppInfo.AppName} — {AppInfo.AppSubtitle}");
        WriteRaw($"Session started: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        WriteRaw($"Build: {AppInfo.BuildStamp}");
        WriteRaw($"Dry-run mode: {(isDryRun ? "YES — no system changes will be made" : "NO — real repair mode")}");
        WriteRaw("========================================");
        WriteRaw("");
    }

    private void WriteRaw(string line)
    {
        OnLogLine?.Invoke(line);
        if (string.IsNullOrEmpty(_logFilePath)) return;
        try
        {
            File.AppendAllText(_logFilePath, line + Environment.NewLine, Encoding.UTF8);
        }
        catch
        {
            // UI still shows the log if disk write fails
        }
    }
}
