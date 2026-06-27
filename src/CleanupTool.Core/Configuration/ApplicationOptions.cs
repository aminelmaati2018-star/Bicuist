namespace CleanupTool.Configuration;

/// <summary>
/// Central application configuration. Defaults derive from <see cref="ProductMetadata"/>.
/// Override via appsettings.json or environment variables.
/// </summary>
public sealed class ApplicationOptions
{
    public const string SectionName = "Application";

    public string LogDirectory { get; init; } = ProductMetadata.LogDirectory;

    public string TestResultsDirectory { get; init; } = ProductMetadata.TestResultsDirectory;

    public string VmTestConfirmationFile { get; init; } = ProductMetadata.VmTestConfirmationFile;

    public string KnownIssuesFileName { get; init; } = "known-issues.json";

    public string RestorePointDescription { get; init; } = ProductMetadata.RestorePointDescription;

    public int ServiceStopTimeoutSeconds { get; init; } = 30;
    public int ServiceStartTimeoutSeconds { get; init; } = 30;
    public int BitsResetTimeoutSeconds { get; init; } = 60;
    public int DismTimeoutSeconds { get; init; } = 1800;
    public int SfcTimeoutSeconds { get; init; } = 1200;
    public int RestorePointTimeoutSeconds { get; init; } = 120;

    public string SoftwareDistributionPath { get; init; } =
        @"C:\Windows\SoftwareDistribution";

    public string Catroot2Path { get; init; } =
        @"C:\Windows\System32\catroot2";

    public string FolderRenameSuffix { get; init; } = ProductMetadata.FolderRenameSuffix;

    public static ApplicationOptions Default { get; } = new();

    public string KnownIssuesPath =>
        Path.Combine(AppContext.BaseDirectory, KnownIssuesFileName);
}
