using WhenMusicArise.Domain.Contracts;

namespace WhenMusicArise.Infrastructure.Tagging;

/// <summary>
/// Elige la estrategia configurada cuando su ejecutable existe; si la ruta
/// falta, intenta inferir la herramienta por el nombre del archivo y, como
/// último recurso, usa el etiquetador integrado.
/// </summary>
public sealed class TaggerStrategyResolver : ITaggerStrategyResolver
{
    private readonly IReadOnlyList<IAudioTaggerStrategy> _strategies;

    public TaggerStrategyResolver(IEnumerable<IAudioTaggerStrategy> strategies)
    {
        ArgumentNullException.ThrowIfNull(strategies);

        _strategies = strategies
            .Where(strategy => strategy is not null)
            .ToList();

        if (_strategies.Count == 0)
        {
            throw new ArgumentException(
                "Se requiere al menos una estrategia de etiquetado.",
                nameof(strategies));
        }
    }

    public IAudioTaggerStrategy Resolve(string? configuredStrategyId, string? executablePath)
    {
        var path = executablePath?.Trim() ?? string.Empty;
        var requested = FindById(configuredStrategyId);

        if (requested is not null && requested.IsAvailable(path))
        {
            return requested;
        }

        var inferred = InferFromExecutableName(path);
        if (inferred is not null && inferred.IsAvailable(path))
        {
            return inferred;
        }

        return FindById(TaggerStrategyIds.BuiltIn)
            ?? _strategies.First(strategy => strategy.IsAvailable(path));
    }

    private IAudioTaggerStrategy? FindById(string? strategyId)
    {
        if (string.IsNullOrWhiteSpace(strategyId))
        {
            return null;
        }

        var trimmed = strategyId.Trim();
        return _strategies.FirstOrDefault(
            strategy => string.Equals(strategy.Id, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    private IAudioTaggerStrategy? InferFromExecutableName(string executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return null;
        }

        string fileName;
        try
        {
            fileName = Path.GetFileNameWithoutExtension(executablePath);
        }
        catch (Exception ex) when (
            ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        if (fileName.Contains("picard", StringComparison.OrdinalIgnoreCase))
        {
            return FindById(TaggerStrategyIds.MusicBrainzPicard);
        }

        if (fileName.Contains("mp3tag", StringComparison.OrdinalIgnoreCase))
        {
            return FindById(TaggerStrategyIds.Mp3tag);
        }

        if (fileName.Contains("kid3", StringComparison.OrdinalIgnoreCase))
        {
            return FindById(TaggerStrategyIds.Kid3);
        }

        return null;
    }
}
