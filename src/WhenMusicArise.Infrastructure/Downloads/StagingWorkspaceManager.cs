namespace WhenMusicArise.Infrastructure.Downloads;

/// <summary>
/// Crea un workspace de staging único por descarga dentro de la carpeta de
/// salida y promueve el archivo final de forma segura.
/// </summary>
public sealed class StagingWorkspaceManager
{
    public const string StagingDirectoryName = ".wma_staging";

    public StagingWorkspace Create(string outputDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);

        var normalizedOutput = Path.GetFullPath(outputDirectory);
        Directory.CreateDirectory(normalizedOutput);

        var stagingRoot = Path.Combine(normalizedOutput, StagingDirectoryName);
        Directory.CreateDirectory(stagingRoot);

        var workspaceDirectory = Path.Combine(stagingRoot, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspaceDirectory);

        return new StagingWorkspace(normalizedOutput, workspaceDirectory);
    }
}

/// <summary>
/// Espacio temporal de una descarga. Al liberarse elimina todo su contenido,
/// incluidos archivos parciales o corruptos.
/// </summary>
public sealed class StagingWorkspace : IAsyncDisposable
{
    private readonly string _outputDirectory;
    private bool _disposed;

    internal StagingWorkspace(string outputDirectory, string workspaceDirectory)
    {
        _outputDirectory = outputDirectory;
        WorkingDirectory = workspaceDirectory;
    }

    public string WorkingDirectory { get; }

    /// <summary>
    /// Mueve un archivo del staging a la carpeta final. Si el nombre ya existe,
    /// añade un sufijo numérico: "Canción (1).mp3", "Canción (2).mp3", etc.
    /// </summary>
    public string Promote(string sourceFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFilePath);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var fullSourcePath = Path.GetFullPath(sourceFilePath);
        if (!IsInsideWorkspace(fullSourcePath))
        {
            throw new ArgumentException(
                "El archivo a promover debe estar dentro del workspace de staging.",
                nameof(sourceFilePath));
        }

        if (!File.Exists(fullSourcePath))
        {
            throw new FileNotFoundException(
                "No se encontró el archivo descargado en staging.",
                fullSourcePath);
        }

        var destinationPath = GetAvailableDestination(Path.GetFileName(fullSourcePath));
        File.Move(fullSourcePath, destinationPath);
        return destinationPath;
    }

    public ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return ValueTask.CompletedTask;
        }

        _disposed = true;

        // Se elimina el workspace completo, incluso si quedaron archivos .part.
        TryDeleteDirectory(WorkingDirectory, recursive: true);

        var stagingRoot = Path.GetDirectoryName(WorkingDirectory);
        if (!string.IsNullOrWhiteSpace(stagingRoot))
        {
            TryDeleteDirectory(stagingRoot, recursive: false);
        }

        return ValueTask.CompletedTask;
    }

    private string GetAvailableDestination(string fileName)
    {
        var destinationPath = Path.Combine(_outputDirectory, fileName);
        if (!File.Exists(destinationPath))
        {
            return destinationPath;
        }

        var baseName = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var suffix = 1;

        do
        {
            destinationPath = Path.Combine(
                _outputDirectory,
                $"{baseName} ({suffix}){extension}");
            suffix++;
        }
        while (File.Exists(destinationPath));

        return destinationPath;
    }

    private bool IsInsideWorkspace(string fullPath)
    {
        var workspaceRoot = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(WorkingDirectory)) + Path.DirectorySeparatorChar;

        return fullPath.StartsWith(
            workspaceRoot,
            OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal);
    }

    private static void TryDeleteDirectory(string path, bool recursive)
    {
        try
        {
            if (!Directory.Exists(path))
            {
                return;
            }

            if (!recursive && Directory.EnumerateFileSystemEntries(path).Any())
            {
                return;
            }

            Directory.Delete(path, recursive);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // La limpieza no debe ocultar el resultado de la descarga.
        }
    }
}
