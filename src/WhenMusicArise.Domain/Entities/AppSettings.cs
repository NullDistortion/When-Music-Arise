namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Configuración persistente de la aplicación. Se serializa como JSON en la
/// carpeta de configuración activa.
/// </summary>
public sealed class AppSettings
{
    public string DownloadDirectory { get; set; } = string.Empty;

    public Enums.FileNamingFormat NamingFormat { get; set; } = Enums.FileNamingFormat.ArtistAndTrack;

    public Enums.AudioQualityTier PreferredQualityTier { get; set; } =
        Enums.AudioQualityTier.Maximum;

    public Enums.AudioOutputFormat PreferredOutputFormat { get; set; } =
        Enums.AudioOutputFormat.Mp3;

    public string TaggerExecutablePath { get; set; } = string.Empty;

    public string SelectedTaggerId { get; set; } = string.Empty;

    public bool AutoLaunchTagger { get; set; }

    public string? UserDisplayName { get; set; }

    public bool ShowWelcomeGreeting { get; set; } = true;

    public Enums.PreferredAuthMode PreferredAuthMode { get; set; } = Enums.PreferredAuthMode.Anonymous;

    public string? BrowserForCookies { get; set; }

    public string? CookiesFilePath { get; set; }

    /// <summary>
    /// Copia superficial segura para editar ajustes desde la UI sin mutar la
    /// instancia que esté siendo utilizada por otra capa.
    /// </summary>
    public AppSettings Clone() => (AppSettings)MemberwiseClone();
}
