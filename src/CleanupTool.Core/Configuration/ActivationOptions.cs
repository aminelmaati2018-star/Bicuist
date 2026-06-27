namespace CleanupTool.Configuration;

/// <summary>Activation server and license file settings. Bound from appsettings.json.</summary>
public sealed class ActivationOptions
{
    public const string SectionName = "Activation";

    public string ServerBase { get; init; } = "https://bicuist.com";

    public int SessionTimeoutMs { get; init; } = 30 * 60 * 1_000;

    public int HttpTimeoutSeconds { get; init; } = 15;

    public string LicenseFolderName { get; init; } = ProductMetadata.LicenseDataFolder;

    public string LicenseFileName { get; init; } = ProductMetadata.LicenseFileName;

    /// <summary>Override via env BICUIST_ACTIVATION_PUBKEY for automated tests only.</summary>
    public string? PublicKeyBase64 { get; init; }

    public string LicensePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            LicenseFolderName,
            LicenseFileName);

    public string LegacyLicensePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            LicenseFolderName,
            LicenseFileName);
}
