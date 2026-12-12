using System.Runtime.InteropServices;
using System.Text.Json;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Binaries;

/// <summary>Asset publicado en un release de GitHub.</summary>
public sealed record GitHubReleaseAsset(string Name, string BrowserDownloadUrl);

/// <summary>Release mínimo necesario para el auto-actualizador.</summary>
public sealed record GitHubRelease(string TagName, IReadOnlyList<GitHubReleaseAsset> Assets);

/// <summary>
/// Lee la respuesta JSON de la API pública de GitHub y selecciona el asset
/// correcto según el sistema operativo y la arquitectura.
/// </summary>
public static class GitHubReleaseParser
{
    public const string ChecksumsAssetName = "SHA2-256SUMS";

    public static GitHubRelease Parse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("tag_name", out var tagElement) ||
            tagElement.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(tagElement.GetString()))
        {
            throw new JsonException("La respuesta de GitHub no contiene un tag_name válido.");
        }

        var assets = new List<GitHubReleaseAsset>();
        if (root.TryGetProperty("assets", out var assetsElement) &&
            assetsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var assetElement in assetsElement.EnumerateArray())
            {
                if (assetElement.ValueKind != JsonValueKind.Object ||
                    !assetElement.TryGetProperty("name", out var nameElement) ||
                    nameElement.ValueKind != JsonValueKind.String ||
                    !assetElement.TryGetProperty("browser_download_url", out var urlElement) ||
                    urlElement.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var name = nameElement.GetString();
                var url = urlElement.GetString();
                if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(url))
                {
                    assets.Add(new GitHubReleaseAsset(name.Trim(), url.Trim()));
                }
            }
        }

        return new GitHubRelease(NormalizeTag(tagElement.GetString()!), assets);
    }

    /// <summary>Busca un asset por nombre exacto (sin distinguir mayúsculas).</summary>
    public static GitHubReleaseAsset? FindAsset(GitHubRelease release, string assetName)
    {
        ArgumentNullException.ThrowIfNull(release);
        ArgumentException.ThrowIfNullOrWhiteSpace(assetName);

        return release.Assets.FirstOrDefault(
            asset => string.Equals(asset.Name, assetName, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Nombre del binario de <c>yt-dlp</c> publicado para la plataforma indicada.
    /// Devuelve <c>null</c> si la combinación no tiene asset oficial.
    /// </summary>
    public static string? SelectYtDlpAssetName(
        OSPlatform platform,
        Architecture architecture)
    {
        if (platform == OSPlatform.Windows)
        {
            return "yt-dlp.exe";
        }

        if (platform == OSPlatform.Linux)
        {
            return architecture switch
            {
                Architecture.X64 => "yt-dlp_linux",
                Architecture.Arm64 => "yt-dlp_linux_aarch64",
                Architecture.Arm => "yt-dlp_linux_armv7l",
                _ => null
            };
        }

        if (platform == OSPlatform.OSX)
        {
            return "yt-dlp_macos";
        }

        return null;
    }

    /// <summary>Quita el prefijo <c>v</c> de las etiquetas de versión.</summary>
    public static string NormalizeTag(string tagName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tagName);

        var trimmed = tagName.Trim();
        return trimmed.Length > 1 && (trimmed[0] == 'v' || trimmed[0] == 'V')
            ? trimmed[1..]
            : trimmed;
    }
}
