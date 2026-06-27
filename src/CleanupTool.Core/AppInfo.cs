namespace CleanupTool;

/// <summary>
/// Backward-compatible aliases for <see cref="ProductMetadata"/>.
/// Prefer ProductMetadata in new code; AppInfo remains for existing UI and test references.
/// </summary>
public static class AppInfo
{
    public const string AppName = ProductMetadata.DisplayName;

    public const string AppSubtitle = ProductMetadata.Subtitle;

    public const string BuildStamp = ProductMetadata.BuildStamp;
}
