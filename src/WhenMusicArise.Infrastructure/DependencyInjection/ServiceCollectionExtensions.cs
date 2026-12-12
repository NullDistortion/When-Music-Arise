using Microsoft.Extensions.DependencyInjection;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Authentication;
using WhenMusicArise.Infrastructure.Binaries;
using WhenMusicArise.Infrastructure.Configuration;
using WhenMusicArise.Infrastructure.Downloads;
using WhenMusicArise.Infrastructure.Processes;
using WhenMusicArise.Infrastructure.Sources;
using WhenMusicArise.Infrastructure.Sources.Spotify;
using WhenMusicArise.Infrastructure.Tagging;

namespace WhenMusicArise.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IConfigPathResolver, SystemConfigPathResolver>();
        services.AddSingleton<ISettingsRepository>(provider =>
            new JsonSettingsRepository(provider.GetRequiredService<IConfigPathResolver>()));
        services.AddSingleton<IExternalProcessLauncher, ShellExternalProcessLauncher>();
        services.AddSingleton<IExternalLinkLauncher, ShellExternalLinkLauncher>();

        // Fase 5: tema persistente y estrategias de etiquetado.
        services.AddSingleton<IThemeRepository>(provider =>
            new JsonThemeRepository(provider.GetRequiredService<IConfigPathResolver>()));
        services.AddSingleton<IAudioTaggerStrategy, BuiltInBasicTaggerStrategy>();
        services.AddSingleton<IAudioTaggerStrategy, MusicBrainzPicardStrategy>();
        services.AddSingleton<IAudioTaggerStrategy, Mp3tagStrategy>();
        services.AddSingleton<IAudioTaggerStrategy, Kid3Strategy>();
        services.AddSingleton<ITaggerStrategyResolver, TaggerStrategyResolver>();

        services.AddSingleton<IExternalProcessRunner, SystemExternalProcessRunner>();

        // Fase 4: auto-actualizador de binarios y diagnóstico del motor.
        var binariesDirectory = BinaryPathResolver.GetDefaultBinariesDirectory();
        services.AddSingleton(_ => new BinaryPathResolver(binariesDirectory));
        services.AddSingleton(_ => new BinaryManifestStore(binariesDirectory));
        services.AddSingleton<BinaryIntegrityVerifier>();
        services.AddSingleton<IBinaryManager>(provider =>
        {
            var httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("WhenMusicArise/1.0");

            return new BinaryManager(
                httpClient,
                provider.GetRequiredService<IExternalProcessRunner>(),
                provider.GetRequiredService<BinaryPathResolver>(),
                provider.GetRequiredService<BinaryManifestStore>(),
                provider.GetRequiredService<BinaryIntegrityVerifier>());
        });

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
                provider.GetRequiredService<YtDlpErrorClassifier>(),
                () => provider
                    .GetRequiredService<IBinaryManager>()
                    .GetExecutablePath(BinaryKind.YtDlp)));

        return services;
    }
}
