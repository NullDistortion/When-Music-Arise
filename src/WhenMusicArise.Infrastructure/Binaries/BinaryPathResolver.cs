using System.Runtime.InteropServices;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Binaries;

/// <summary>
/// Resuelve la ruta de un ejecutable: primero la carpeta gestionada por la
/// aplicación, después junto al ejecutable y finalmente el <c>PATH</c>.
/// </summary>
public sealed class BinaryPathResolver
{
    private readonly Func<BinaryKind, string?> _systemResolver;

    public BinaryPathResolver(
        string binariesDirectory,
        Func<BinaryKind, string?>? systemResolver = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(binariesDirectory);

        BinariesDirectory = Path.GetFullPath(binariesDirectory.Trim());
        _systemResolver = systemResolver ?? FindDefaultSystemPath;
    }

    public string BinariesDirectory { get; }

    /// <summary>Carpeta de binarios del usuario según el sistema operativo.</summary>
    public static string GetDefaultBinariesDirectory()
    {
        if (OperatingSystem.IsWindows())
        {
            var localAppData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrWhiteSpace(localAppData))
            {
                return Path.Combine(localAppData, "WhenMusicArise", "bin");
            }

            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(profile, "AppData", "Local", "WhenMusicArise", "bin");
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(home, ".local", "share", "WhenMusicArise", "bin");
    }

    public static string GetExecutableFileName(BinaryKind kind)
    {
        var baseName = kind switch
        {
            BinaryKind.YtDlp => "yt-dlp",
            BinaryKind.Ffmpeg => "ffmpeg",
            BinaryKind.Deno => "deno",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Binario desconocido.")
        };

        return OperatingSystem.IsWindows() ? baseName + ".exe" : baseName;
    }

    public string GetManagedPath(BinaryKind kind) =>
        Path.Combine(BinariesDirectory, GetExecutableFileName(kind));

    public bool IsManaged(BinaryKind kind) => File.Exists(GetManagedPath(kind));

    /// <summary>Primera ruta existente para el binario, o <c>null</c> si falta.</summary>
    public string? FindInstalledPath(BinaryKind kind)
    {
        var managedPath = GetManagedPath(kind);
        return File.Exists(managedPath) ? managedPath : _systemResolver(kind);
    }

    /// <summary>
    /// Ruta a pasar al motor: la detectada o el nombre simple para que el
    /// sistema operativo intente resolverlo en el <c>PATH</c>.
    /// </summary>
    public string ResolveExecutionPath(BinaryKind kind) =>
        FindInstalledPath(kind) ?? GetExecutableFileName(kind);

    private static string? FindDefaultSystemPath(BinaryKind kind)
    {
        var fileName = GetExecutableFileName(kind);
        var baseDirectory = AppContext.BaseDirectory;

        var bundledCandidates = new[]
        {
            Path.Combine(baseDirectory, fileName),
            Path.Combine(baseDirectory, "bin", fileName)
        };

        foreach (var candidate in bundledCandidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return FindOnPath(fileName);
    }

    private static string? FindOnPath(string fileName)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        foreach (var directory in path.Split(
                     Path.PathSeparator,
                     StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            try
            {
                var candidate = Path.Combine(directory, fileName);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            catch (Exception ex) when (
                ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                // Una entrada inválida del PATH no debe impedir buscar en las demás.
            }
        }

        return null;
    }
}
