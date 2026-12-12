using System.Diagnostics;
using WhenMusicArise.Application.Processes;

namespace WhenMusicArise.Infrastructure.Processes;

/// <summary>
/// Abre enlaces HTTP(S) con el navegador predeterminado del sistema.
/// </summary>
public sealed class ShellExternalLinkLauncher : IExternalLinkLauncher
{
    public Task OpenAsync(Uri uri, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(uri);
        cancellationToken.ThrowIfCancellationRequested();

        if (!uri.IsAbsoluteUri ||
            (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException(
                "Solo se pueden abrir enlaces HTTP o HTTPS.",
                nameof(uri));
        }

        Process.Start(new ProcessStartInfo(uri.AbsoluteUri)
        {
            UseShellExecute = true
        });

        return Task.CompletedTask;
    }
}
