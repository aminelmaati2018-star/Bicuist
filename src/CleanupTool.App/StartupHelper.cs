namespace CleanupTool;

/// <summary>Best-effort persistent extract folder for single-file republish (helps 2nd+ launch when set before process start).</summary>
internal static class StartupHelper
{
    internal static void ConfigureBundledRuntimeExtract()
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                ProductMetadata.LicenseDataFolder,
                "runtime");
            Directory.CreateDirectory(dir);
            Environment.SetEnvironmentVariable("DOTNET_BUNDLE_EXTRACT_BASE_DIR", dir);
        }
        catch
        {
            // Best effort — default temp extract still works.
        }
    }
}
