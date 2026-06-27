using CleanupTool.Activation;
using CleanupTool.Composition;
using CleanupTool.Services;

namespace CleanupTool;

/// <summary>
/// Entry point for Cleanup Tool — Windows Update Loop Recovery Utility.
/// </summary>
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        StartupHelper.ConfigureBundledRuntimeExtract();
        StartupLog.Write("Main entered");

        if (args.Contains("--headless-dry-run", StringComparer.OrdinalIgnoreCase))
            return HeadlessDryRunRunner.RunAsync().GetAwaiter().GetResult();

        if (args.Contains("--diagnose-only", StringComparer.OrdinalIgnoreCase))
            return DiagnoseOnlyRunner.RunAsync().GetAwaiter().GetResult();

        if (args.Contains("--vm-real-test", StringComparer.OrdinalIgnoreCase))
        {
            bool hasSnapshotFlag = args.Contains("--confirm-vm-snapshot", StringComparer.OrdinalIgnoreCase);
            return VmRealTestRunner.RunAsync(hasSnapshotFlag).GetAwaiter().GetResult();
        }

        var knownFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "--headless-dry-run",
            "--diagnose-only",
            "--vm-real-test",
            "--confirm-vm-snapshot"
        };

        var unrecognized = args
            .Where(a => a.StartsWith("--", StringComparison.OrdinalIgnoreCase))
            .Where(a => !knownFlags.Contains(a))
            .ToList();

        if (unrecognized.Count > 0)
        {
            Console.Error.WriteLine($"{ProductMetadata.DisplayName} — {ProductMetadata.Subtitle}");
            Console.Error.WriteLine();
            Console.Error.WriteLine($"Unknown flag(s): {string.Join(", ", unrecognized)}");
            Console.Error.WriteLine();
            Console.Error.WriteLine("Known flags:");
            Console.Error.WriteLine("  (none)                              Open the WinForms UI");
            Console.Error.WriteLine("  --headless-dry-run                  Automated dry-run test — no system changes");
            Console.Error.WriteLine("  --diagnose-only                     Read-only scan and diagnosis — no repair");
            Console.Error.WriteLine("  --vm-real-test --confirm-vm-snapshot  Real repair inside a Windows VM snapshot");
            Console.Error.WriteLine();
            Console.Error.WriteLine("No system changes were made.");
            return 2;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        Application.ThreadException += (_, e) =>
        {
            MessageBox.Show(
                $"An unexpected error occurred:\n\n{e.Exception.Message}\n\nPlease check the log file at:\nC:\\ProgramData\\CleanupTool\\Logs\\",
                $"{ProductMetadata.DisplayName} — Unexpected Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            string message = e.ExceptionObject is Exception ex
                ? ex.Message
                : e.ExceptionObject?.ToString() ?? "Unknown error";

            MessageBox.Show(
                $"A critical error occurred:\n\n{message}\n\nPlease check the log file at:\nC:\\ProgramData\\CleanupTool\\Logs\\",
                $"{ProductMetadata.DisplayName} — Critical Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };

        Application.Run(new StartupApplicationContext(args));
        return 0;
    }
}
