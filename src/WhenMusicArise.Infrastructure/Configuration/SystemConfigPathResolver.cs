using System.Text;
using WhenMusicArise.Domain.Contracts;

namespace WhenMusicArise.Infrastructure.Configuration;

/// <summary>
/// Resolución multiplataforma de la carpeta de configuración con paridad
/// funcional respecto a <c>src/utils/path_helper.py</c>.
/// </summary>
public sealed class SystemConfigPathResolver : IConfigPathResolver
{
    public const string EnvironmentVariableName = "WMA_CONFIG_DIR";
    public const string PointerFileName = "config_dir.txt";

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private readonly Func<string?> _environmentVariableProvider;
    private readonly string _defaultDirectory;

    public SystemConfigPathResolver()
        : this(
            () => Environment.GetEnvironmentVariable(EnvironmentVariableName),
            GetDefaultDirectoryForCurrentPlatform())
    {
    }

    /// <summary>
    /// Constructor para pruebas: permite inyectar el proveedor de la variable de
    /// entorno y una carpeta predeterminada aislada.
    /// </summary>
    public SystemConfigPathResolver(
        Func<string?> environmentVariableProvider,
        string defaultDirectory)
    {
        _environmentVariableProvider = environmentVariableProvider
            ?? throw new ArgumentNullException(nameof(environmentVariableProvider));

        ArgumentException.ThrowIfNullOrWhiteSpace(defaultDirectory);
        _defaultDirectory = NormalizeDirectory(defaultDirectory);
    }

    public string DefaultDirectory => _defaultDirectory;

    public string PointerFilePath => Path.Combine(_defaultDirectory, PointerFileName);

    public async Task<string> ResolveActiveDirectoryAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var environmentDirectory = _environmentVariableProvider()?.Trim();
        var activeDirectory = !string.IsNullOrEmpty(environmentDirectory)
            ? NormalizeOrFallback(environmentDirectory)
            : NormalizeOrFallback(await ReadPointerAsync(cancellationToken));

        try
        {
            Directory.CreateDirectory(activeDirectory);
            return activeDirectory;
        }
        catch (Exception ex) when (
            (ex is IOException or UnauthorizedAccessException) &&
            !string.Equals(activeDirectory, _defaultDirectory, PathComparison))
        {
            // Una redirección inaccesible no debe impedir el arranque.
            Directory.CreateDirectory(_defaultDirectory);
            return _defaultDirectory;
        }
    }

    public async Task<string> SetActiveDirectoryAsync(
        string directory,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        var normalizedDirectory = NormalizeDirectory(directory);
        Directory.CreateDirectory(normalizedDirectory);
        Directory.CreateDirectory(_defaultDirectory);

        await File.WriteAllTextAsync(
            PointerFilePath,
            normalizedDirectory,
            Utf8WithoutBom,
            cancellationToken);

        return normalizedDirectory;
    }

    public async Task<string> ResetToDefaultAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (File.Exists(PointerFilePath))
        {
            File.Delete(PointerFilePath);
        }

        return await ResolveActiveDirectoryAsync(cancellationToken);
    }

    /// <summary>Carpeta estándar según el sistema operativo.</summary>
    public static string GetDefaultDirectoryForCurrentPlatform()
    {
        if (OperatingSystem.IsWindows())
        {
            var applicationData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (!string.IsNullOrWhiteSpace(applicationData))
            {
                return Path.Combine(applicationData, "WhenMusicArise");
            }

            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(profile, "AppData", "Roaming", "WhenMusicArise");
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(home, ".config", "when-music-arise");
    }

    private async Task<string?> ReadPointerAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(PointerFilePath))
            {
                return null;
            }

            var content = await File.ReadAllTextAsync(PointerFilePath, cancellationToken);
            return content.Trim();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private string NormalizeOrFallback(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return _defaultDirectory;
        }

        try
        {
            return NormalizeDirectory(candidate);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return _defaultDirectory;
        }
    }

    private static string NormalizeDirectory(string directory) =>
        Path.GetFullPath(ExpandUserHome(directory.Trim()));

    private static string ExpandUserHome(string path)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(home))
        {
            return path;
        }

        if (path == "~")
        {
            return home;
        }

        if (path.StartsWith("~/", StringComparison.Ordinal) ||
            path.StartsWith("~\\", StringComparison.Ordinal))
        {
            return Path.Combine(home, path[2..]);
        }

        return path;
    }
}
