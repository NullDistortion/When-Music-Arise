using System.ComponentModel;
using System.Diagnostics;

namespace WhenMusicArise.Infrastructure.Authentication;

/// <summary>
/// Comprueba procesos reales del sistema operativo. Chrome, Edge, Brave y el
/// resto de navegadores Chromium mantienen procesos en segundo plano que
/// bloquean la extracción de cookies en Windows.
/// </summary>
public sealed class SystemBrowserProcessProbe : IBrowserProcessProbe
{
    public bool IsRunning(string browserKey)
    {
        if (!BrowserCatalog.TryGet(browserKey, out var browser))
        {
            return false;
        }

        foreach (var processName in browser.ProcessNames)
        {
            Process[] processes;

            try
            {
                processes = Process.GetProcessesByName(processName);
            }
            catch (Exception ex) when (
                ex is InvalidOperationException or Win32Exception or NotSupportedException)
            {
                // La comprobación preventiva nunca debe impedir la descarga por
                // un problema de permisos al enumerar procesos.
                continue;
            }

            try
            {
                if (processes.Length > 0)
                {
                    return true;
                }
            }
            finally
            {
                foreach (var process in processes)
                {
                    process.Dispose();
                }
            }
        }

        return false;
    }
}
