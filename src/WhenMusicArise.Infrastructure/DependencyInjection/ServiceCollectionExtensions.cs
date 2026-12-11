using Microsoft.Extensions.DependencyInjection;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Infrastructure.Configuration;
using WhenMusicArise.Infrastructure.Processes;

namespace WhenMusicArise.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IConfigPathResolver, SystemConfigPathResolver>();
        services.AddSingleton<ISettingsRepository>(provider =>
            new JsonSettingsRepository(provider.GetRequiredService<IConfigPathResolver>()));
        services.AddSingleton<IExternalProcessLauncher, ShellExternalProcessLauncher>();
        return services;
    }
}
