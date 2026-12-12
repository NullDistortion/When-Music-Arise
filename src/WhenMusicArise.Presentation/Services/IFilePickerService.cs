namespace WhenMusicArise.Presentation.Services;

/// <summary>
/// Diálogos nativos de selección de archivos y carpetas de Avalonia.
/// </summary>
public interface IFilePickerService
{
    Task<string?> PickFolderAsync(
        string title,
        string? suggestedPath = null,
        CancellationToken cancellationToken = default);

    Task<string?> PickExecutableAsync(
        string title,
        string? suggestedPath = null,
        CancellationToken cancellationToken = default);

    Task<string?> PickCookiesFileAsync(
        string title,
        string? suggestedPath = null,
        CancellationToken cancellationToken = default);
}
