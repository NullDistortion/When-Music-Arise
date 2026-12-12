using WhenMusicArise.Application.Processes;

namespace WhenMusicArise.Infrastructure.Tagging;

/// <summary>
/// Utilidades compartidas por las estrategias externas: validación de rutas y
/// construcción de argumentos sin concatenar cadenas.
/// </summary>
internal static class TaggerLaunchSupport
{
    public static bool ExecutableExists(string? configuredPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            return false;
        }

        try
        {
            return File.Exists(Path.GetFullPath(configuredPath.Trim()));
        }
        catch (Exception ex) when (
            ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    public static string GetExecutablePath(string configuredPath)
    {
        if (!ExecutableExists(configuredPath))
        {
            throw new FileNotFoundException(
                $"No se encontró el ejecutable del etiquetador: {configuredPath}",
                configuredPath);
        }

        return Path.GetFullPath(configuredPath.Trim());
    }

    public static string GetTargetDirectory(string targetDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDirectory);

        var fullPath = Path.GetFullPath(targetDirectory.Trim());
        if (!Directory.Exists(fullPath))
        {
            throw new DirectoryNotFoundException(
                $"No se encontró la carpeta de descargas: {fullPath}");
        }

        return fullPath;
    }

    public static IReadOnlyList<string> GetFilesOrDirectory(
        string targetDirectory,
        IReadOnlyList<string> completedFiles)
    {
        var directory = GetTargetDirectory(targetDirectory);
        var files = new List<string>();

        foreach (var completedFile in completedFiles)
        {
            if (string.IsNullOrWhiteSpace(completedFile))
            {
                continue;
            }

            try
            {
                var fullPath = Path.GetFullPath(completedFile.Trim());
                if (File.Exists(fullPath))
                {
                    files.Add(fullPath);
                }
            }
            catch (Exception ex) when (
                ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                // Un archivo individual inválido no invalida la carpeta completa.
            }
        }

        return files.Count > 0 ? files : [directory];
    }

    public static Task LaunchExternalAsync(
        IExternalProcessLauncher launcher,
        string executablePath,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken) =>
        launcher.LaunchAsync(executablePath, arguments, cancellationToken);
}
