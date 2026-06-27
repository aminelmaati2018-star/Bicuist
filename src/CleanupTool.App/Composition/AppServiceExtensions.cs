using CleanupTool.Activation;
using CleanupTool.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CleanupTool.Composition;

internal static class AppServiceExtensions
{
    internal static IServiceCollection AddCleanupToolApp(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ActivationOptions>(configuration.GetSection(ActivationOptions.SectionName));

        services.AddHttpClient(ActivationService.HttpClientName, (sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<ActivationOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(opts.HttpTimeoutSeconds);
        });

        services.AddSingleton<ILicenseService, LicenseService>();
        services.AddSingleton<IActivationService, ActivationService>();
        services.AddTransient<ActivationForm>();
        services.AddTransient<MainForm>();

        return services;
    }
}
