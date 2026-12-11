using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using WhenMusicArise.Application.DependencyInjection;
using WhenMusicArise.Infrastructure.DependencyInjection;
using WhenMusicArise.Presentation.DependencyInjection;
using WhenMusicArise.Presentation.Views;

namespace WhenMusicArise.Presentation;

public partial class App : Avalonia.Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // CommunityToolkit.Mvvm gestiona la validación; se evita duplicar la de DataAnnotations.
            DisableAvaloniaDataAnnotationValidation();

            var services = new ServiceCollection()
                .AddApplication()
                .AddInfrastructure()
                .AddPresentation()
                .BuildServiceProvider();

            desktop.MainWindow = services.GetRequiredService<MainWindow>();
            desktop.Exit += (_, _) => services.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void DisableAvaloniaDataAnnotationValidation()
    {
        var plugins = BindingPlugins.DataValidators
            .OfType<DataAnnotationsValidationPlugin>()
            .ToArray();

        foreach (var plugin in plugins)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}
