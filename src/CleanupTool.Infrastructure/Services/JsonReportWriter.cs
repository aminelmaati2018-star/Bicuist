using System.Reflection;
using System.Text.Json;

namespace CleanupTool.Services;

/// <summary>
/// Writes structured JSON reports to the test-results folder.
/// Shared by all headless CLI runners.
/// </summary>
internal static class JsonReportWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    internal static void Write<T>(string folder, string fileName, T payload)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, fileName);
            File.WriteAllText(path, JsonSerializer.Serialize(payload, SerializerOptions));
        }
        catch
        {
            // Best effort — callers must not fail if report write fails
        }
    }

    internal static string TimestampedFileName(string prefix, string extension = ".json") =>
        $"{prefix}-{DateTime.Now:yyyyMMdd-HHmmss}{extension}";
}

/// <summary>
/// Shared helpers for headless CLI test runners.
/// </summary>
internal static class RunnerBase
{
    internal static string GetAppVersion() =>
        Assembly.GetEntryAssembly()
            ?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion?.Split('+')[0]
        ?? Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion?.Split('+')[0]
        ?? "0.1.0";
}
