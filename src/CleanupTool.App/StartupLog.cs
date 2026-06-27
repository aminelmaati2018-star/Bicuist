namespace CleanupTool;

/// <summary>File log for startup diagnostics (%LocalAppData%\Bicuist\startup.log).</summary>
internal static class StartupLog
{
    internal static void Write(string message)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}";
        TryAppend(ProductMetadata.StartupLogPath, line);
        TryAppend(Path.Combine(ProductMetadata.LogDirectory, "startup.log"), line);
    }

    private static void TryAppend(string path, string line)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, line);
        }
        catch
        {
            // ignore
        }
    }
}
