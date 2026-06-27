using CleanupTool.Activation;
using CleanupTool.Composition;
using CleanupTool.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CleanupTool;

internal sealed class StartupApplicationContext : ApplicationContext
{
    private readonly string[] _args;
    private readonly StartupSplash _splash;
    private IHost? _appHost;
    private IServiceScope? _appScope;
    private bool _openingMain;

    internal StartupApplicationContext(string[] args)
    {
        _args = args;
        StartupReadySignal.Clear();
        StartupLog.Write("StartupApplicationContext ctor");

        _splash = new StartupSplash();
        _splash.FormClosing += (_, e) =>
        {
            if (_openingMain) return;
            if (e.CloseReason == CloseReason.UserClosing)
                ExitThread();
        };
        _splash.Shown += (_, _) => StartupLog.Write("Splash shown");
        _splash.Show();

        Task.Run(InitializeAsync)
            .ContinueWith(
                t => _splash.BeginInvoke(() => OnInitializeComplete(t)),
                CancellationToken.None,
                TaskContinuationOptions.None,
                TaskScheduler.Default);
    }

    private (IHost Host, bool Activated) InitializeAsync()
    {
        StartupLog.Write("Host build begin");
        var host = ApplicationHost.Build(_args);
        StartupLog.Write("Host build done");
        var license = host.Services.GetRequiredService<ILicenseService>();
        var licensePath = host.Services.GetRequiredService<IOptions<ActivationOptions>>().Value.LicensePath;
        var activated = license.IsActivated();
        StartupLog.Write($"Activated={activated} licensePath={licensePath}");
        return (host, activated);
    }

    private void OnInitializeComplete(Task<(IHost Host, bool Activated)> task)
    {
        StartupLog.Write("OnInitializeComplete");

        if (task.IsFaulted)
        {
            StartupLog.Write("Init fault: " + task.Exception?.GetBaseException().Message);
            ShowStartupError(task.Exception?.GetBaseException());
            return;
        }

        (_appHost, var activated) = task.Result;

        if (!activated)
        {
            _splash.BeginInvoke(ShowActivationGate);
            return;
        }

        OpenMainForm();
    }

    private void ShowActivationGate()
    {
        StartupLog.Write("Showing activation");
        _splash.SetStatus("Opening activation…");

        try
        {
            StartupLog.Write("ActivationForm build begin");
            using var gateScope = _appHost!.Services.CreateScope();
            var gate = gateScope.ServiceProvider.GetRequiredService<ActivationForm>();
            StartupLog.Write("ActivationForm build done");

            gate.Shown += (_, _) =>
            {
                _splash.Hide();
                StartupLog.Write("ActivationForm shown");
            };

            if (gate.ShowDialog() != DialogResult.OK)
            {
                var license = _appHost!.Services.GetRequiredService<ILicenseService>();
                if (!license.IsActivated())
                {
                    ExitThread();
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            StartupLog.Write("Activation fault: " + ex.Message);
            ShowStartupError(ex);
            return;
        }

        StartupReadySignal.Clear();
        OpenMainForm();
    }

    private void OpenMainForm()
    {
        _openingMain = true;
        _splash.SetStatus("Opening Bicuist…");
        _splash.Show();

        try
        {
            _appScope ??= _appHost!.Services.CreateScope();
            StartupLog.Write("MainForm build begin");
            var mainForm = _appScope.ServiceProvider.GetRequiredService<MainForm>();
            StartupLog.Write("MainForm build done");

            MainForm = mainForm;
            mainForm.Show();
            mainForm.BringToFront();
            mainForm.Activate();
            StartupLog.Write("MainForm shown");

            if (!_splash.IsDisposed)
                _splash.Hide();
        }
        catch (Exception ex)
        {
            _openingMain = false;
            StartupLog.Write("OpenMainForm fault: " + ex.Message);
            ShowStartupError(ex);
        }
    }

    private void ShowStartupError(Exception? ex)
    {
        MessageBox.Show(
            ex?.Message ?? "Startup failed.",
            ProductMetadata.DisplayName,
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _appScope?.Dispose();
            _appHost?.Dispose();
        }

        base.Dispose(disposing);
    }
}
