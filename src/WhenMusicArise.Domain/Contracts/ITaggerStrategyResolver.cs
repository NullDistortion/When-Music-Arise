namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Selecciona la estrategia de etiquetado según el identificador configurado y
/// la disponibilidad real del ejecutable externo.
/// </summary>
public interface ITaggerStrategyResolver
{
    /// <summary>
    /// Devuelve la estrategia solicitada si está disponible; en caso contrario
    /// infiere la herramienta por el nombre del ejecutable o recurre al
    /// etiquetador integrado.
    /// </summary>
    IAudioTaggerStrategy Resolve(string? configuredStrategyId, string? executablePath);
}
