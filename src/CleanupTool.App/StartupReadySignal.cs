namespace CleanupTool;

/// <summary>Tells the download bootstrap when this process has a live, painted UI.</summary>
internal static class StartupReadySignal
{
    internal static string TokenPath => ProductMetadata.ReadyTokenPath;

    internal static bool LaunchedFromBootstrap =>
        string.Equals(
            Environment.GetEnvironmentVariable("BICUIST_FROM_BOOTSTRAP"),
            "1",
            StringComparison.Ordinal);

    internal static void Clear()
    {
        try
        {
            if (File.Exists(TokenPath))
                File.Delete(TokenPath);
        }
        catch
        {
            // ignore
        }
    }

    internal static void MarkReady()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TokenPath)!);
            File.WriteAllText(TokenPath, DateTime.UtcNow.ToString("O"));
        }
        catch
        {
            // ignore
        }
    }

    internal static bool IsReady()
    {
        try
        {
            return File.Exists(TokenPath);
        }
        catch
        {
            return false;
        }
    }
}
