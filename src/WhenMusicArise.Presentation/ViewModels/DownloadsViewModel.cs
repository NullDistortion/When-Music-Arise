namespace WhenMusicArise.Presentation.ViewModels;

public sealed class DownloadsViewModel : ViewModelBase
{
    public string Title => "Descargas";

    public string Description =>
        "Pega enlaces de música y sigue el progreso de cada pista desde un único lugar.";

    public string PhaseNotice =>
        "El motor yt-dlp, la carpeta staging y la cancelación atómica se incorporan en la Fase 2.";
}
