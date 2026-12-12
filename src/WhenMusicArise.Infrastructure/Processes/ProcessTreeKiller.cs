using System.ComponentModel;
using System.Diagnostics;

namespace WhenMusicArise.Infrastructure.Processes;

/// <summary>
/// Finaliza un proceso y todos sus hijos (por ejemplo, <c>yt-dlp</c> y el
/// <c>ffmpeg</c> que lanza para convertir el audio).
/// </summary>
public static class ProcessTreeKiller
{
    public static bool TryKill(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);

        try
        {
            if (process.HasExited)
            {
                return false;
            }

            process.Kill(entireProcessTree: true);
            return true;
        }
        catch (Exception ex) when (
            ex is InvalidOperationException or
                  Win32Exception or
                  NotSupportedException or
                  AggregateException)
        {
            // El proceso pudo terminar entre la comprobación y el Kill.
            return false;
        }
    }
}
