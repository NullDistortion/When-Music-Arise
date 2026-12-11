using Microsoft.Extensions.DependencyInjection;
using WhenMusicArise.Application.Settings;

namespace WhenMusicArise.Application.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IAppSettingsService, AppSettingsService>();
        return services;
    }
}
