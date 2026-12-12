using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Sources;

namespace WhenMusicArise.Infrastructure.Downloads;

/// <summary>
/// Construye la lista de argumentos de <c>yt-dlp</c> sin concatenar cadenas, de
/// modo que los valores del usuario nunca se interpreten como opciones.
/// </summary>
public sealed class YtDlpArgumentBuilder
{
    private const string TitleSuffixPattern =
        @"(?i)\s*[\[\(][^\]\)]*(?:official|music|video|audio|lyric|letra|subtitulado|sub\s*espa[nñ]ol|hd|4k)[^\]\)]*[\]\)]";

    /// <summary>
    /// Sobrecarga de compatibilidad: resuelve la URL como fuente genérica y
    /// aplica el archivo de cookies indicado, si existe.
    /// </summary>
    public IReadOnlyList<string> Build(DownloadRequest request, string stagingDirectory)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(stagingDirectory);

        var resolved = new ResolvedMediaRequest(
            "Genérico",
            request.Url.Trim(),
            request.QualityTier,
            request.OutputFormat,
            YtDlpQualityProfiles.GetFormatSelector(
                SourceQualityProfile.Default,
                request.QualityTier),
            YtDlpQualityProfiles.GetAudioQuality(request.OutputFormat, request.QualityTier));

        IReadOnlyList<string> authenticationArguments =
            string.IsNullOrWhiteSpace(request.CookiesFilePath)
                ? Array.Empty<string>()
                : ["--cookies", request.CookiesFilePath.Trim()];

        return Build(request, resolved, authenticationArguments, stagingDirectory);
    }

    public IReadOnlyList<string> Build(
        DownloadRequest request,
        ResolvedMediaRequest resolved,
        IReadOnlyList<string> authenticationArguments,
        string stagingDirectory)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(resolved);
        ArgumentNullException.ThrowIfNull(authenticationArguments);
        ArgumentException.ThrowIfNullOrWhiteSpace(stagingDirectory);

        if (string.IsNullOrWhiteSpace(resolved.TargetUrl))
        {
            throw new ArgumentException(
                "La solicitud resuelta no contiene una URL de destino.",
                nameof(resolved));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(
            resolved.FormatSelector,
            nameof(resolved));

        if (!Enum.IsDefined(request.NamingFormat))
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.NamingFormat,
                "El formato de nombrado no es válido.");
        }

        if (!Enum.IsDefined(resolved.OutputFormat))
        {
            throw new ArgumentOutOfRangeException(
                nameof(resolved),
                resolved.OutputFormat,
                "El formato de audio no es válido.");
        }

        if (!Enum.IsDefined(resolved.QualityTier))
        {
            throw new ArgumentOutOfRangeException(
                nameof(resolved),
                resolved.QualityTier,
                "El nivel de calidad no es válido.");
        }

        var arguments = new List<string>
        {
            "--newline",
            "--windows-filenames",
            "--embed-metadata"
        };

        if (!resolved.IsCollection)
        {
            arguments.Add("--no-playlist");
        }

        if (resolved.OutputFormat == AudioOutputFormat.Mp3)
        {
            arguments.Add("-x");
            arguments.Add("--audio-format");
            arguments.Add("mp3");
            arguments.Add("--audio-quality");
            arguments.Add(string.IsNullOrWhiteSpace(resolved.AudioQuality)
                ? "0"
                : resolved.AudioQuality);
        }

        arguments.Add("-f");
        arguments.Add(resolved.FormatSelector);

        // 1) Limpiar el sufijo "- Topic" del canal antes de usarlo como fallback.
        arguments.Add("--replace-in-metadata");
        arguments.Add("uploader");
        arguments.Add(@"\s*-\s*Topic$");
        arguments.Add(string.Empty);

        // 2) Sanear el título ANTES de extraer artista y pista.
        arguments.Add("--replace-in-metadata");
        arguments.Add("title");
        arguments.Add(@"\s*(?://|\|).*$");
        arguments.Add(string.Empty);

        arguments.Add("--replace-in-metadata");
        arguments.Add("title");
        arguments.Add(TitleSuffixPattern);
        arguments.Add(string.Empty);

        // 3) Extraer artista y pista del título ya limpio.
        arguments.Add("--parse-metadata");
        arguments.Add("title:%(artist)s - %(track)s");

        arguments.Add("-o");
        arguments.Add(Path.Combine(stagingDirectory, GetOutputTemplate(request.NamingFormat)));

        arguments.AddRange(authenticationArguments);
        arguments.Add(resolved.TargetUrl.Trim());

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
