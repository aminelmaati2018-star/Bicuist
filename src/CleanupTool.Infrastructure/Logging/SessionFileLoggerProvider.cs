using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace CleanupTool.Infrastructure.Logging;

/// <summary>
/// Writes log lines to the active session file under ApplicationOptions.LogDirectory.
/// Registered as a singleton; session path is set by LogService.BeginSession.
/// </summary>
public sealed class SessionFileLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentDictionary<string, SessionFileLogger> _loggers = new();

    internal string? SessionFilePath { get; set; }
    internal Action<string>? LineWrittenHandler;

    internal void RaiseLineWritten(string line) => LineWrittenHandler?.Invoke(line);

    public ILogger CreateLogger(string categoryName) =>
        _loggers.GetOrAdd(categoryName, name => new SessionFileLogger(name, this));

    public void Dispose() => _loggers.Clear();
}

internal sealed class SessionFileLogger : ILogger
{
    private readonly string _category;
    private readonly SessionFileLoggerProvider _provider;

    public SessionFileLogger(string category, SessionFileLoggerProvider provider)
    {
        _category = category;
        _provider = provider;
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel)) return;
        string message = formatter(state, exception);
        if (exception != null)
            message += Environment.NewLine + exception;

        string line = $"[{DateTime.Now:HH:mm:ss}] [{MapLevel(logLevel),-5}] [{_category}] {message}";
        _provider.RaiseLineWritten(line);

        if (string.IsNullOrEmpty(_provider.SessionFilePath)) return;
        try
        {
            File.AppendAllText(_provider.SessionFilePath, line + Environment.NewLine);
        }
        catch
        {
            // File write failures must not crash repair
        }
    }

    private static string MapLevel(LogLevel level) => level switch
    {
        LogLevel.Trace => "TRACE",
        LogLevel.Debug => "DEBUG",
        LogLevel.Information => "INFO",
        LogLevel.Warning => "WARN",
        LogLevel.Error => "ERROR",
        LogLevel.Critical => "CRIT",
        _ => level.ToString().ToUpperInvariant()
    };
}
