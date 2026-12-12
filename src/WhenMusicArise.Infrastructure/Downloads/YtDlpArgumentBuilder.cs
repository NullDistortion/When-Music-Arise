using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Downloads;

/// <summary>
/// Construye la lista de argumentos de <c>yt-dlp</c> sin concatenar cadenas, de
/// modo que los valores del usuario nunca se interpreten como opciones.
/// </summary>
public sealed class YtDlpArgumentBuilder
{
    private const string TitleSuffixPattern =
        @"(?i)\s*[\[\(][^\]\)]*(?:official|music|video|audio|lyric|letra|subtitulado|sub\s*espa[nñ]ol|hd|4k)[^\]\)]*[\]\)]";

    public IReadOnlyList<string> Build(DownloadRequest request, string stagingDirectory)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(stagingDirectory);

        var arguments = new List<string>
        {
            "-x",
            "--audio-format", "mp3",
            "--audio-quality", "0",
            "--embed-metadata",
            "--no-playlist",
            "--newline",
            "--windows-filenames",

            // 1) Limpiar el sufijo "- Topic" del canal antes de usarlo como fallback.
            "--replace-in-metadata", "uploader", @"\s*-\s*Topic$", string.Empty,

            // 2) Sanear el título ANTES de extraer artista y pista.
            "--replace-in-metadata", "title", @"\s*(?://|\|).*$", string.Empty,
            "--replace-in-metadata", "title", TitleSuffixPattern, string.Empty,

            // 3) Extraer artista y pista del título ya limpio.
            "--parse-metadata", "title:%(artist)s - %(track)s",

            "-o", Path.Combine(stagingDirectory, GetOutputTemplate(request.NamingFormat))
        };

        if (!string.IsNullOrWhiteSpace(request.CookiesFilePath))
        {
            arguments.Add("--cookies");
            arguments.Add(request.CookiesFilePath.Trim());
        }

        arguments.Add(request.Url.Trim());
        return arguments;
    }

    public static string GetOutputTemplate(FileNamingFormat format) => format switch
    {
        FileNamingFormat.ArtistAndTrack =>
            "%(artist,uploader)s - %(track,title)s.%(ext)s",
        FileNamingFormat.ArtistTrackAndAlbum =>
            "%(artist,uploader)s - %(track,title)s%(album& - {}|)s.%(ext)s",
        FileNamingFormat.TrackOnly =>
            "%(track,title)s.%(ext)s",
        _ => throw new ArgumentOutOfRangeException(
            nameof(format),
            format,
            "El formato de nombrado no es válido.")
    };
}
