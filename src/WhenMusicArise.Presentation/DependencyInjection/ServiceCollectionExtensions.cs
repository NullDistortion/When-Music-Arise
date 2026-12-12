using Microsoft.Extensions.DependencyInjection;
using WhenMusicArise.Presentation.Services;
using WhenMusicArise.Presentation.ViewModels;
using WhenMusicArise.Presentation.Views;

namespace WhenMusicArise.Presentation.DependencyInjection;

/// <summary>
/// Punto único de registro de la capa de presentación.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSingleton<IFilePickerService, StorageProviderFilePicker>();
        services.AddSingleton<IConfirmationService, ConfirmationService>();
        services.AddSingleton<ThemeApplicatorService>();

        services.AddSingleton<DownloadsViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<AppearanceViewModel>();
        services.AddSingleton<MainWindowViewModel>();

        services.AddSingleton<MainWindow>();
        return services;
    }
}
