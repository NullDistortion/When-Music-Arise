using System.Diagnostics;
using System.Text;
using WhenMusicArise.Application.Processes;

namespace WhenMusicArise.Infrastructure.Processes;

/// <summary>
/// Ejecuta procesos externos redirigidos, captura su salida y garantiza que la
/// cancelación elimine el árbol completo de procesos.
/// </summary>
public sealed class SystemExternalProcessRunner : IExternalProcessRunner
{
    public async Task<ExternalProcessResult> RunAsync(
        ExternalProcessRequest request,
        Action<string>? onStandardOutputLine = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ExecutablePath);
        ArgumentNullException.ThrowIfNull(request.Arguments);

        var startInfo = new ProcessStartInfo
        {
            FileName = request.ExecutablePath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = request.WorkingDirectory ?? Environment.CurrentDirectory,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        foreach (var argument in request.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };

        if (!process.Start())
        {
            throw new InvalidOperationException(
                $"No se pudo iniciar el proceso '{request.ExecutablePath}'.");
        }

        var standardOutput = new List<string>();
        var standardError = new List<string>();

        var outputTask = ReadLinesAsync(process.StandardOutput, standardOutput, onStandardOutputLine);
        var errorTask = ReadLinesAsync(process.StandardError, standardError, onStandardOutputLine: null);

        var wasCanceled = false;
        using var registration = cancellationToken.Register(
            static state => ProcessTreeKiller.TryKill((Process)state!),
            process);

        try
        {
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                wasCanceled = true;
                ProcessTreeKiller.TryKill(process);
                await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            }
        }

        await Task.WhenAll(outputTask, errorTask).ConfigureAwait(false);

        return new ExternalProcessResult(
            process.ExitCode,
            string.Join(Environment.NewLine, standardOutput),
            string.Join(Environment.NewLine, standardError),
            wasCanceled);
    }

    private static async Task ReadLinesAsync(
        StreamReader reader,
        ICollection<string> lines,
        Action<string>? onStandardOutputLine)
    {
        while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line)
        {
            lines.Add(line);
            onStandardOutputLine?.Invoke(line);
        }
    }
}
