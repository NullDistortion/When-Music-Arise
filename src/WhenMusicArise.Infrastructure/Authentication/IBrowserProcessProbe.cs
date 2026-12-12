namespace WhenMusicArise.Infrastructure.Authentication;

/// <summary>
/// Abstracción de la comprobación de procesos para poder simular navegadores
/// abiertos en las pruebas unitarias.
/// </summary>
public interface IBrowserProcessProbe
{
    bool IsRunning(string browserKey);
}
