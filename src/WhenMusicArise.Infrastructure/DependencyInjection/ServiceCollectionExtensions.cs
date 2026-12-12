using Microsoft.Extensions.DependencyInjection;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Infrastructure.Authentication;
using WhenMusicArise.Infrastructure.Configuration;
using WhenMusicArise.Infrastructure.Downloads;
using WhenMusicArise.Infrastructure.Processes;
using WhenMusicArise.Infrastructure.Sources;
using WhenMusicArise.Infrastructure.Sources.Spotify;

namespace WhenMusicArise.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IConfigPathResolver, SystemConfigPathResolver>();
        services.AddSingleton<ISettingsRepository>(provider =>
            new JsonSettingsRepository(provider.GetRequiredService<IConfigPathResolver>()));
        services.AddSingleton<IExternalProcessLauncher, ShellExternalProcessLauncher>();

        services.AddSingleton<IExternalProcessRunner, SystemExternalProcessRunner>();

        // Fase 3: fuentes múltiples, autenticación y clasificación de errores.
        services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(15) });
        services.AddSingleton<ISpotifyMetadataProvider, SpotifyMetadataClient>();
        services.AddSingleton<IBrowserProcessProbe, SystemBrowserProcessProbe>();
        services.AddSingleton<IAuthStrategyFactory, AuthStrategyFactory>();

        services.AddSingleton<IMediaSourceStrategy, YouTubeSourceStrategy>();
        services.AddSingleton<IMediaSourceStrategy, SoundCloudSourceStrategy>();
        services.AddSingleton<IMediaSourceStrategy, BandcampAndFreeAudioStrategy>();
        services.AddSingleton<IMediaSourceStrategy, SpotifyMetadataBridgeStrategy>();
        services.AddSingleton<IMediaSourceStrategy, FallbackGenericStrategy>();
        services.AddSingleton<IMediaSourceResolver, MediaSourceResolver>();

        services.AddSingleton<YtDlpArgumentBuilder>();
        services.AddSingleton<YtDlpProgressParser>();
        services.AddSingleton<YtDlpErrorClassifier>();
        services.AddSingleton<StagingWorkspaceManager>();
        services.AddSingleton<IDownloadEngine>(provider =>
            new YtDlpEngine(
                provider.GetRequiredService<IExternalProcessRunner>(),
                provider.GetRequiredService<YtDlpArgumentBuilder>(),
                provider.GetRequiredService<YtDlpProgressParser>(),
                provider.GetRequiredService<StagingWorkspaceManager>(),
                provider.GetRequiredService<IMediaSourceResolver>(),
                provider.GetRequiredService<IAuthStrategyFactory>(),
                provider.GetRequiredService<YtDlpErrorClassifier>()));

        return services;
    }
}
