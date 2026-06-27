using CleanupTool;
using CleanupTool.Configuration;

namespace CleanupTool.Tests.Unit;

public class ProductMetadataTests
{
    [Fact] public void DisplayName_IsBicuist() => Assert.Equal("Bicuist", ProductMetadata.DisplayName);
    [Fact] public void ExecutableBaseName_IsCleanupTool() => Assert.Equal("CleanupTool", ProductMetadata.ExecutableBaseName);
    [Fact] public void ProgramDataFolder_IsCleanupTool() => Assert.Equal("CleanupTool", ProductMetadata.ProgramDataFolder);
    [Fact] public void LicenseDataFolder_IsBicuist() => Assert.Equal("Bicuist", ProductMetadata.LicenseDataFolder);
    [Fact] public void AppInfo_MatchesProductMetadata() {
        Assert.Equal(ProductMetadata.DisplayName, AppInfo.AppName);
        Assert.Equal(ProductMetadata.Subtitle, AppInfo.AppSubtitle);
        Assert.Equal(ProductMetadata.BuildStamp, AppInfo.BuildStamp);
    }
    [Fact] public void LogDirectory_UnderProgramData() => Assert.Contains(ProductMetadata.ProgramDataFolder, ProductMetadata.LogDirectory);
    [Fact] public void DefaultOptions_UseProductMetadataPaths() {
        Assert.Equal(ProductMetadata.LogDirectory, ApplicationOptions.Default.LogDirectory);
        Assert.Equal(ProductMetadata.RestorePointDescription, ApplicationOptions.Default.RestorePointDescription);
    }
}
