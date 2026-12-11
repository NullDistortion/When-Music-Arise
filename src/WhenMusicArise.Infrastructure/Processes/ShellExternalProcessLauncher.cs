using System.Diagnostics;
using WhenMusicArise.Application.Processes;

namespace WhenMusicArise.Infrastructure.Processes;

/// <summary>
/// Lanza herramientas de escritorio desacopladas del proceso de la aplicación.
/// </summary>
public sealed class ShellExternalProcessLauncher : IExternalProcessLauncher
{
    public Task LaunchAsync(
        string executablePath,
        IReadOnlyList<string>? arguments = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        cancellationToken.ThrowIfCancellationRequested();

        var fullPath = Path.GetFullPath(executablePath.Trim());
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                $"No se encontró el ejecutable configurado: {fullPath}",
                fullPath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = fullPath,
            UseShellExecute = true,
            WorkingDirectory = Path.GetDirectoryName(fullPath) ?? Environment.CurrentDirectory
        };

        if (arguments is not null)
        {
            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }
        }

        Process.Start(startInfo);
        return Task.CompletedTask;
    }
}
