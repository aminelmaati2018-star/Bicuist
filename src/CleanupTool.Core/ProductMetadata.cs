namespace CleanupTool;

/// <summary>
/// Single source of truth for product naming and on-disk layout.
///
/// Branding policy:
///   <list type="bullet">
///     <item><see cref="DisplayName"/> — user-facing UI (Bicuist)</item>
///     <item><see cref="ExecutableBaseName"/> — stable binary name (CleanupTool.exe)</item>
///     <item><see cref="ProgramDataFolder"/> — logs, test results, VM markers under ProgramData</item>
///     <item><see cref="LicenseDataFolder"/> — activation license file folder</item>
///   </list>
/// </summary>
public static class ProductMetadata
{
    /// <summary>Primary user-facing product name shown in the WinForms UI.</summary>
    public const string DisplayName = "Bicuist";

    /// <summary>Legacy / CLI banner name; kept for console output and older docs.</summary>
    public const string LegacyProductName = "Cleanup Tool";

    public const string Subtitle = "Windows Update Loop Recovery Utility";

    /// <summary>Assembly and published EXE base name (without .exe).</summary>
    public const string ExecutableBaseName = "CleanupTool";

    public const string ExecutableFileName = $"{ExecutableBaseName}.exe";

    /// <summary>Root folder under %ProgramData% for logs and test artifacts.</summary>
    public const string ProgramDataFolder = "CleanupTool";

    /// <summary>Folder under %ProgramData% for the activation license file.</summary>
    public const string LicenseDataFolder = "Bicuist";

    public const string LicenseFileName = "license.json";

    public const string BuildStamp = "2026-06-20-bicuist-ui-screenshot-visual";

    public const string RestorePointDescription = "Bicuist Restore Point";

    public const string FolderRenameSuffix = "old-cleanup-tool";

    public const string Company = "Bicuist";

    /// <summary>Public download page — free instant download, monetization explained on site/video.</summary>
    public const string WebsiteUrl = "https://bicuist.com";

    public const string Copyright = "Bicuist 2026";

    public const string Version = "0.1.0";

    public static string ProgramDataRoot =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            ProgramDataFolder);

    public static string LogDirectory => Path.Combine(ProgramDataRoot, "Logs");

    public static string TestResultsDirectory => Path.Combine(ProgramDataRoot, "TestResults");

    public static string VmTestConfirmationFile =>
        Path.Combine(ProgramDataRoot, "VM_TEST_CONFIRMED.txt");

    public static string LicensePath =>
        Path.Combine(LocalDataRoot, LicenseFileName);

    /// <summary>Installed payload (multi-file app) — separate from data/logs folder.</summary>
    public static string LocalInstallRoot =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            LicenseDataFolder);

    public static string LocalDataRoot =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            LicenseDataFolder);

    public static string StartupLogPath => Path.Combine(LocalDataRoot, "startup.log");

    public static string ReadyTokenPath => Path.Combine(LocalDataRoot, "ready.token");
}
