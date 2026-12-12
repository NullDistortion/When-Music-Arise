using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace WhenMusicArise.Presentation.Services;

/// <summary>
/// Implementación basada en <c>TopLevel.StorageProvider</c> (API oficial de Avalonia 11).
/// </summary>
public sealed class StorageProviderFilePicker : IFilePickerService
{
    public async Task<string?> PickFolderAsync(
        string title,
        string? suggestedPath = null,
        CancellationToken cancellationToken = default)
    {
        var topLevel = GetTopLevel();
        if (topLevel is null)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var options = new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        };

        var suggestedFolder = await TryGetSuggestedFolderAsync(topLevel, suggestedPath);
        if (suggestedFolder is not null)
        {
            options.SuggestedStartLocation = suggestedFolder;
        }

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(options);
        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }

    public async Task<string?> PickExecutableAsync(
        string title,
        string? suggestedPath = null,
        CancellationToken cancellationToken = default)
    {
        var topLevel = GetTopLevel();
        if (topLevel is null)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var fileTypes = new List<FilePickerFileType>();
        if (OperatingSystem.IsWindows())
        {
            fileTypes.Add(new FilePickerFileType("Ejecutables")
            {
                Patterns = ["*.exe"]
            });
        }

        fileTypes.Add(new FilePickerFileType("Todos los archivos")
        {
            Patterns = ["*"]
        });

        var options = new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = fileTypes
        };

        var suggestedFolder = await TryGetSuggestedFolderAsync(topLevel, suggestedPath);
        if (suggestedFolder is not null)
        {
            options.SuggestedStartLocation = suggestedFolder;
        }

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(options);
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    public async Task<string?> PickCookiesFileAsync(
        string title,
        string? suggestedPath = null,
        CancellationToken cancellationToken = default)
    {
        var topLevel = GetTopLevel();
        if (topLevel is null)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var options = new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Archivo de cookies")
                {
                    Patterns = ["*.txt"]
                },
                new FilePickerFileType("Todos los archivos")
                {
                    Patterns = ["*"]
                }
            ]
        };

        var suggestedFolder = await TryGetSuggestedFolderAsync(topLevel, suggestedPath);
        if (suggestedFolder is not null)
        {
            options.SuggestedStartLocation = suggestedFolder;
        }

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(options);
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    private static TopLevel? GetTopLevel() =>
        Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow
            : null;

    private static async Task<IStorageFolder?> TryGetSuggestedFolderAsync(
        TopLevel topLevel,
        string? suggestedPath)
    {
        if (string.IsNullOrWhiteSpace(suggestedPath))
        {
            return null;
        }

        try
        {
            var directory = Directory.Exists(suggestedPath)
                ? suggestedPath
                : Path.GetDirectoryName(suggestedPath);

            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                return null;
            }

            return await topLevel.StorageProvider.TryGetFolderFromPathAsync(directory);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
