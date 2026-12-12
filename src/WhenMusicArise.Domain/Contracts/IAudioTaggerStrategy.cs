namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Estrategia de integración con una herramienta de etiquetado. Permite añadir
/// Picard, Mp3tag, Kid3 o el etiquetador integrado sin tocar el motor de
/// descarga ni sus controladores.
/// </summary>
public interface IAudioTaggerStrategy
{
    /// <summary>Identificador estable de la estrategia.</summary>
    string Id { get; }

    /// <summary>Nombre presentado al usuario.</summary>
    string DisplayName { get; }

    /// <summary>
    /// Indica si la estrategia puede ejecutarse con la ruta configurada. El
    /// etiquetador integrado siempre está disponible.
    /// </summary>
    bool IsAvailable(string configuredPath);

    /// <summary>
    /// Abre la herramienta externa o ejecuta el etiquetado integrado. La ruta
    /// del ejecutable puede estar vacía para el etiquetador integrado.
    /// </summary>
    Task LaunchAsync(
        string executablePath,
        string targetDirectory,
        IReadOnlyList<string> completedFiles,
        CancellationToken cancellationToken);
}
