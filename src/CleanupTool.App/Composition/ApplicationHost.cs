using CleanupTool.Infrastructure.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CleanupTool.Composition;

/// <summary>
/// WinForms composition root — wires infrastructure + UI forms.
/// </summary>
public static class ApplicationHost
{
    public static IHost Build(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // CreateDefaultBuilder registers EventLog on Windows — can block 30+ seconds without admin.
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);

        builder.Services.AddCleanupToolInfrastructure(builder.Configuration, includeRepair: true);
        builder.Services.AddCleanupToolApp(builder.Configuration);

        return builder.Build();
    }
}
