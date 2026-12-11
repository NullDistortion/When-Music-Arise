namespace WhenMusicArise.Presentation.Services;

/// <summary>
/// Solicita confirmación explícita antes de ejecutar acciones destructivas.
/// </summary>
public interface IConfirmationService
{
    Task<bool> ConfirmAsync(
        string title,
        string message,
        string confirmText = "Continuar",
        string cancelText = "Cancelar");
}
