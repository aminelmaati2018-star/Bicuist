using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;

namespace CleanupTool.Launcher;

internal static class Program
{
    private const string ProductName = "Bicuist";

    [STAThread]
    private static void Main(string[] args)
    {
        BootstrapLog.Write("Bootstrap started.");
        ApplicationConfiguration.Initialize();
        Application.Run(new LauncherApplicationContext(args));
    }

    private sealed class LauncherApplicationContext : ApplicationContext
    {
        private readonly string[] _args;
        private readonly LauncherSplash _splash;
        private System.Windows.Forms.Timer? _waitTimer;
        private Process? _child;
        private int _waitTicks;

        internal LauncherApplicationContext(string[] args)
        {
            _args = args;
            _splash = new LauncherSplash();
            _splash.Show();

            Task.Run(() => PayloadInstaller.EnsureInstalled(_splash.SetStatus))
                .ContinueWith(
                    t => _splash.BeginInvoke(() => OnInstallComplete(t)),
                    CancellationToken.None,
                    TaskContinuationOptions.None,
                    TaskScheduler.Default);
        }

        private void OnInstallComplete(Task<string> task)
        {
            if (task.IsFaulted)
            {
                var ex = task.Exception?.GetBaseException();
                BootstrapLog.Write("Install failed: " + ex?.Message);
                if (ex?.InnerException is { } inner)
                    BootstrapLog.Write("Install inner: " + inner.Message);

                MessageBox.Show(
                    PayloadInstaller.DescribeInstallFailure(ex),
                    ProductName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                ExitThread();
                return;
            }

            var appExe = task.Result;
            BootstrapLog.Write("Launching " + appExe);
            ReadySignal.Clear();
            _splash.SetStatus("Starting Bicuist…");

            try
            {
                var workDir = Path.GetDirectoryName(appExe)!;
                var childArgs = QuoteArgs(_args);
                _child = Process.Start(new ProcessStartInfo(appExe)
                {
                    UseShellExecute = false,
                    WorkingDirectory = workDir,
                    Arguments = childArgs
                }) ?? throw new InvalidOperationException("Process.Start returned null.");

                BootstrapLog.Write("Child pid=" + _child.Id + " cwd=" + workDir);
                BeginWaitForUi();
            }
            catch (Exception ex)
            {
                BootstrapLog.Write("Launch failed: " + ex.Message);
                MessageBox.Show(
                    $"Could not start Bicuist:\n\n{ex.Message}",
                    ProductName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                ExitThread();
            }
        }

        private void BeginWaitForUi()
        {
            _waitTicks = 0;
            _waitTimer = new System.Windows.Forms.Timer { Interval = 200 };
            _waitTimer.Tick += (_, _) => OnWaitTick();
            _waitTimer.Start();
        }

        private static bool HasCliArgs(string[] args) =>
            args.Any(a => a.StartsWith("--", StringComparison.Ordinal));

        private void OnWaitTick()
        {
            _waitTicks++;

            if (HasCliArgs(_args))
            {
                if (_child is { HasExited: true })
                {
                    BootstrapLog.Write("CLI child exited code=" + _child.ExitCode);
                    Environment.ExitCode = _child.ExitCode;
                    FinishBootstrap();
                    return;
                }

                if (_waitTicks >= 900)
                {
                    BootstrapLog.Write("CLI child timed out.");
                    Environment.ExitCode = 1;
                    FinishBootstrap();
                }

                return;
            }

            if (ReadySignal.IsReady())
            {
                BootstrapLog.Write("Ready token detected.");
                FinishBootstrap();
                return;
            }

            if (_waitTicks >= 900)
            {
                BootstrapLog.Write("Timed out waiting for ready token.");
                FinishBootstrap();
            }
        }

        private void FinishBootstrap()
        {
            _waitTimer?.Stop();
            _waitTimer?.Dispose();
            _waitTimer = null;
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _waitTimer?.Dispose();
                _child?.Dispose();
            }

            base.Dispose(disposing);
        }

        private static string QuoteArgs(IEnumerable<string> args)
        {
            static string Quote(string arg) =>
                arg.Contains('"') || arg.Contains(' ')
                    ? $"\"{arg.Replace("\"", "\\\"")}\""
                    : arg;

            return string.Join(' ', args.Select(Quote));
        }
    }
}

internal static class ReadySignal
{
    private static string TokenPath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Bicuist",
            "ready.token");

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

internal static class PayloadInstaller
{
    private const string PayloadUrl = "https://bicuist.com/download/payload.zip";
    private const string VersionUrl = "https://bicuist.com/download/payload.version";
    private const int MaxDownloadAttempts = 4;

    private static string InstallRoot =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "Bicuist");

    internal static string AppExePath => Path.Combine(InstallRoot, "CleanupTool.exe");

    private static string VersionPath => Path.Combine(InstallRoot, "version.txt");

    internal static string DescribeInstallFailure(Exception? ex)
    {
        var msg = ex?.Message ?? "";
        var inner = ex?.InnerException?.Message ?? "";

        if (msg.Contains("decrypt", StringComparison.OrdinalIgnoreCase) ||
            inner.Contains("decrypt", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("hash mismatch", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("not a zip", StringComparison.OrdinalIgnoreCase))
        {
            return "Bicuist could not download its update files.\n\n" +
                   "This usually means the connection was interrupted or the server was updating.\n\n" +
                   "Please wait 30 seconds and run the installer again.\n\n" +
                   "If it keeps failing, check your internet connection and try:\n" +
                   "https://bicuist.com/get";
        }

        return string.IsNullOrWhiteSpace(msg)
            ? "Install failed. Please try again from https://bicuist.com/get"
            : msg;
    }

    internal static string EnsureInstalled(Action<string>? report)
    {
        report?.Invoke("Starting…");

        var remoteVersion = FetchRemoteVersion();
        if (IsInstalled(remoteVersion))
        {
            report?.Invoke("Ready.");
            return AppExePath;
        }

        Directory.CreateDirectory(InstallRoot);

        var tempZip = Path.Combine(Path.GetTempPath(), $"bicuist-payload-{Guid.NewGuid():N}.zip");
        try
        {
            DownloadPayloadWithRetry(tempZip, remoteVersion, report);

            var version = remoteVersion == "unknown"
                ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(tempZip)))
                : remoteVersion;

            report?.Invoke("Installing…");
            foreach (var file in Directory.EnumerateFiles(InstallRoot))
                File.Delete(file);
            foreach (var dir in Directory.EnumerateDirectories(InstallRoot))
                Directory.Delete(dir, recursive: true);

            ZipFile.ExtractToDirectory(tempZip, InstallRoot, overwriteFiles: true);
            File.WriteAllText(VersionPath, version);
        }
        finally
        {
            if (File.Exists(tempZip))
                File.Delete(tempZip);
        }

        if (!File.Exists(AppExePath))
            throw new InvalidOperationException("Install finished but CleanupTool.exe was not found.");

        report?.Invoke("Ready.");
        return AppExePath;
    }

    private static bool IsInstalled(string remoteVersion)
    {
        if (!File.Exists(AppExePath))
            return false;

        if (remoteVersion == "unknown")
            return File.Exists(VersionPath);

        if (!File.Exists(VersionPath))
            return false;

        var local = File.ReadAllText(VersionPath).Trim();
        return string.Equals(local, remoteVersion, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsValidVersionHash(string value) =>
        value.Length == 64 && value.All(static c => Uri.IsHexDigit(c));

    private static string FetchRemoteVersion()
    {
        Exception? last = null;
        for (int attempt = 1; attempt <= MaxDownloadAttempts; attempt++)
        {
            using var http = CreateClient();
            try
            {
                var version = http.GetStringAsync(VersionUrl).GetAwaiter().GetResult().Trim();
                if (IsValidVersionHash(version))
                    return version;

                BootstrapLog.Write($"Version fetch attempt {attempt}: invalid payload ({version.Length} chars)");
                last = new InvalidOperationException("Server returned an invalid version marker.");
            }
            catch (Exception ex)
            {
                BootstrapLog.Write($"Version fetch attempt {attempt} failed: {ex.Message}");
                last = ex;
            }

            Thread.Sleep(attempt * 1500);
        }

        BootstrapLog.Write("Version fetch exhausted retries: " + last?.Message);
        return "unknown";
    }

    private static void DownloadPayloadWithRetry(string destPath, string expectedVersion, Action<string>? report)
    {
        Exception? last = null;
        for (int attempt = 1; attempt <= MaxDownloadAttempts; attempt++)
        {
            try
            {
                if (attempt > 1)
                    report?.Invoke($"Downloading… retry {attempt}/{MaxDownloadAttempts}");
                else
                    report?.Invoke("Downloading…");

                DownloadPayloadOnce(destPath, report);
                ValidatePayloadZip(destPath, expectedVersion);
                BootstrapLog.Write($"Payload download OK attempt {attempt}");
                return;
            }
            catch (Exception ex)
            {
                last = ex;
                BootstrapLog.Write($"Payload download attempt {attempt} failed: {ex.Message}");
                if (ex.InnerException is { } inner)
                    BootstrapLog.Write("  inner: " + inner.Message);
                if (File.Exists(destPath))
                    File.Delete(destPath);
                Thread.Sleep(attempt * 2000);
            }
        }

        throw new InvalidOperationException(
            "Could not download Bicuist update files after several attempts.",
            last);
    }

    private static void ValidatePayloadZip(string path, string expectedVersion)
    {
        var info = new FileInfo(path);
        if (info.Length < 1024 * 1024)
            throw new InvalidOperationException($"Download incomplete ({info.Length} bytes).");

        Span<byte> sig = stackalloc byte[4];
        using (var fs = File.OpenRead(path))
        {
            if (fs.Read(sig) != 4)
                throw new InvalidOperationException("Download incomplete (missing zip header).");
        }

        if (sig[0] != 0x50 || sig[1] != 0x4B)
            throw new InvalidOperationException("Download corrupt (not a zip file).");

        if (expectedVersion == "unknown")
            return;

        var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        if (!string.Equals(hash, expectedVersion, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Download corrupt (hash mismatch).");
    }

    private static void DownloadPayloadOnce(string destPath, Action<string>? report)
    {
        using var http = CreateClient();
        using var response = http.GetAsync(PayloadUrl, HttpCompletionOption.ResponseHeadersRead)
            .GetAwaiter().GetResult();
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength ?? -1;
        using var input = response.Content.ReadAsStream();
        using var output = File.Create(destPath);

        var buffer = new byte[81920];
        long readTotal = 0;
        int read;
        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            output.Write(buffer, 0, read);
            readTotal += read;
            if (total > 0)
            {
                var pct = (int)(readTotal * 100 / total);
                report?.Invoke($"Downloading… {pct}%");
            }
        }

        output.Flush();
        if (total > 0 && readTotal != total)
            throw new InvalidOperationException($"Download incomplete ({readTotal}/{total} bytes).");
    }

    private static HttpClient CreateClient()
    {
        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        };

        var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("BicuistBootstrap/1.0");
        return client;
    }
}

internal static class BootstrapLog
{
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Bicuist",
        "bootstrap.log");

    internal static void Write(string message)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch
        {
            // ignore
        }
    }
}

internal sealed class LauncherSplash : Form
{
    private readonly Label _statusLabel;
    private readonly System.Windows.Forms.Timer _animTimer;
    private int _pulse;

    internal LauncherSplash()
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ControlBox = false;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(380, 130);
        BackColor = Color.FromArgb(0x00, 0x78, 0xD4);
        Text = "Bicuist";

        Controls.Add(new Label
        {
            Text = "Bicuist",
            Bounds = new Rectangle(0, 28, 380, 32),
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleCenter
        });

        _statusLabel = new Label
        {
            Text = "Starting…",
            Bounds = new Rectangle(0, 68, 380, 24),
            Font = new Font("Segoe UI", 10f),
            ForeColor = Color.FromArgb(0x9B, 0xBE, 0xE8),
            TextAlign = ContentAlignment.MiddleCenter
        };
        Controls.Add(_statusLabel);

        Controls.Add(new Label
        {
            Text = "Please wait — do not close this window.",
            Bounds = new Rectangle(20, 96, 340, 20),
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Color.FromArgb(0x9B, 0xBE, 0xE8),
            TextAlign = ContentAlignment.MiddleCenter
        });

        _animTimer = new System.Windows.Forms.Timer { Interval = 450 };
        _animTimer.Tick += (_, _) =>
        {
            if (_statusLabel.Text.StartsWith("Starting", StringComparison.Ordinal))
            {
                _pulse = (_pulse + 1) % 4;
                _statusLabel.Text = "Starting" + new string('.', _pulse);
            }
        };
        _animTimer.Start();
    }

    internal void SetStatus(string text)
    {
        if (IsDisposed)
            return;

        if (InvokeRequired)
        {
            BeginInvoke(() => SetStatus(text));
            return;
        }

        _statusLabel.Text = text;
        Refresh();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _animTimer.Dispose();
        base.Dispose(disposing);
    }
}
