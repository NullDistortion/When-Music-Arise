using WhenMusicArise.Domain.Contracts;
using TagFile = TagLib.File;

namespace WhenMusicArise.Infrastructure.Tagging;

/// <summary>
/// Etiquetador integrado sin dependencias externas. Usa TagLibSharp para
/// completar Artista, Título y Álbum cuando los metadatos incrustados por
/// <c>yt-dlp</c> no están presentes o están incompletos.
/// </summary>
public sealed class BuiltInBasicTaggerStrategy : IAudioTaggerStrategy
{
    private static readonly HashSet<string> AudioExtensions = new(
        [".mp3", ".m4a", ".opus", ".ogg", ".oga", ".webm", ".flac", ".wav", ".aac"],
        StringComparer.OrdinalIgnoreCase);

    public string Id => TaggerStrategyIds.BuiltIn;

    public string DisplayName => "Etiquetador básico integrado";

    public bool IsAvailable(string configuredPath) => true;

    public async Task LaunchAsync(
        string executablePath,
        string targetDirectory,
        IReadOnlyList<string> completedFiles,
        CancellationToken cancellationToken)
    {
        var directory = TaggerLaunchSupport.GetTargetDirectory(targetDirectory);
        var files = CollectAudioFiles(directory, completedFiles, cancellationToken);

        if (files.Count == 0)
        {
            return;
        }

        await Task.Run(
                () => TagFiles(files, cancellationToken),
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static List<string> CollectAudioFiles(
        string directory,
        IReadOnlyList<string> completedFiles,
        CancellationToken cancellationToken)
    {
        var files = new List<string>();

        foreach (var completedFile in completedFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(completedFile))
            {
                continue;
            }

            try
            {
                var fullPath = Path.GetFullPath(completedFile.Trim());
                if (File.Exists(fullPath) && AudioExtensions.Contains(Path.GetExtension(fullPath)))
                {
                    files.Add(fullPath);
                }
            }
            catch (Exception ex) when (
                ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                // Se continúa con el resto de archivos.
            }
        }

        if (files.Count > 0)
        {
            return files;
        }

        foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (AudioExtensions.Contains(Path.GetExtension(file)))
            {
                files.Add(file);
            }
        }

        return files;
    }

    private static void TagFiles(
        IReadOnlyList<string> files,
        CancellationToken cancellationToken)
    {
        var taggedCount = 0;
        Exception? firstFailure = null;

        foreach (var filePath in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                if (TryTagFile(filePath))
                {
                    taggedCount++;
                }
            }
            catch (Exception ex) when (
                ex is TagLib.CorruptFileException or TagLib.UnsupportedFormatException or
                IOException or UnauthorizedAccessException or ArgumentException)
            {
                firstFailure ??= ex;
            }
        }

        if (taggedCount == 0 && firstFailure is not null)
        {
            throw new InvalidOperationException(
                $"No se pudo etiquetar ningún archivo de audio: {firstFailure.Message}",
                firstFailure);
        }
    }

    private static bool TryTagFile(string filePath)
    {
        using var file = TagFile.Create(filePath);
        var tag = file.Tag;
        var baseName = Path.GetFileNameWithoutExtension(file.Name);
        var parts = baseName.Split(
            " - ",
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var artist = parts.Length >= 2 ? parts[0] : null;
        var title = parts.Length >= 2 ? parts[1] : parts[0];
        var album = parts.Length >= 3 ? string.Join(" - ", parts.Skip(2)) : null;
        var changed = false;

        if (string.IsNullOrWhiteSpace(tag.Title) ||
            string.Equals(tag.Title, baseName, StringComparison.OrdinalIgnoreCase))
        {
            tag.Title = title;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(artist) is false &&
            (tag.Performers is null ||
             tag.Performers.Length == 0 ||
             tag.Performers.All(string.IsNullOrWhiteSpace)))
        {
            tag.Performers = [artist];
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(album) is false && string.IsNullOrWhiteSpace(tag.Album))
        {
            tag.Album = album;
            changed = true;
        }

        if (changed)
        {
            file.Save();
        }

        return changed;
    }
}
