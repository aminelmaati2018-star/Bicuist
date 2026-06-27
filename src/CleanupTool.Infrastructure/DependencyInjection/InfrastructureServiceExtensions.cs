using CleanupTool.Abstractions;
using CleanupTool.Configuration;
using CleanupTool.Infrastructure.Logging;
using CleanupTool.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CleanupTool.Infrastructure.DependencyInjection;

/// <summary>
/// Registers infrastructure services (scan, diagnose, repair).
/// UI composition is in CleanupTool.App.Composition.ApplicationHost.
/// </summary>
public static class InfrastructureServiceExtensions
{
    public static IServiceScope CreateRepairScope() =>
        BuildScope(includeRepair: true);

    public static IServiceScope CreateDiagnoseScope() =>
        BuildScope(includeRepair: false);

    public static void AddCleanupToolInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool includeRepair)
    {
        services.Configure<ApplicationOptions>(
            configuration.GetSection(ApplicationOptions.SectionName));

        services.AddSingleton<SessionFileLoggerProvider>();
        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.SetMinimumLevel(LogLevel.Debug);
            builder.Services.AddSingleton<ILoggerProvider>(sp =>
                sp.GetRequiredService<SessionFileLoggerProvider>());
        });

        AddCoreServices(services);
        if (includeRepair)
            AddRepairServices(services);
    }

    private static IServiceScope BuildScope(bool includeRepair)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables(prefix: "BICUIST_")
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddCleanupToolInfrastructure(configuration, includeRepair);
        return services.BuildServiceProvider().CreateScope();
    }

    private static void AddCoreServices(IServiceCollection services)
    {
        services.AddSingleton<IAdminService, AdminService>();
        services.AddScoped<ILogService, LogService>();
        services.AddScoped<ISystemInfoService, SystemInfoService>();
        services.AddScoped<IWindowsUpdateDetector, WindowsUpdateDetector>();
        services.AddScoped<IDiagnosticAnalyzer, DiagnosticAnalyzer>();
    }

    private static void AddRepairServices(IServiceCollection services)
    {
        services.AddScoped<ICommandRunner, CommandRunner>();
        services.AddScoped<IServiceManager, ServiceManager>();
        services.AddScoped<IRestorePointService, RestorePointService>();
        services.AddScoped<IRepairEngine, RepairEngine>();
    }
}
