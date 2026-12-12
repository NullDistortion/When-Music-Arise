namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Identificadores estables de las estrategias de etiquetado. La UI y la capa
/// de infraestructura comparten estas constantes para no duplicar cadenas.
/// </summary>
public static class TaggerStrategyIds
{
    public const string MusicBrainzPicard = "musicbrainz-picard";

    public const string Mp3tag = "mp3tag";

    public const string Kid3 = "kid3";

    public const string BuiltIn = "built-in";
}
