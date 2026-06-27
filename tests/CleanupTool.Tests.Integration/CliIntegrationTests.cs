using System.Diagnostics;

namespace CleanupTool.Tests.Integration;

public class CliIntegrationTests
{
    [Fact]
    public void DiagnoseOnly_ExitsZero()
    {
        int code = RunApp("--diagnose-only");
        Assert.Equal(0, code);
    }

    [Fact]
    public void HeadlessDryRun_ExitsZero()
    {
        int code = RunApp("--headless-dry-run");
        Assert.Equal(0, code);
    }

    [Fact]
    public void UnknownFlag_ExitsTwo()
    {
        int code = RunApp("--fake-unknown-flag-integration");
        Assert.Equal(2, code);
    }

    private static int RunApp(params string[] args)
    {
        string exe = Path.Combine(AppContext.BaseDirectory, "CleanupTool.dll");
        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"\"{exe}\" {string.Join(' ', args)}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var p = Process.Start(psi)!;
        p.WaitForExit(120_000);
        return p.ExitCode;
    }
}
