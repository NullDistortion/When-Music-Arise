using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using WhenMusicArise.Presentation.ViewModels;
using WhenMusicArise.Presentation.Views;

namespace WhenMusicArise.Presentation.Services;

public sealed class ConfirmationService : IConfirmationService
{
    public async Task<bool> ConfirmAsync(
        string title,
        string message,
        string confirmText = "Continuar",
        string cancelText = "Cancelar")
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is not
            IClassicDesktopStyleApplicationLifetime { MainWindow: { } owner })
        {
            return false;
        }

        var viewModel = new ConfirmationDialogViewModel(title, message, confirmText, cancelText);
        var dialog = new ConfirmationDialog(viewModel);
        return await dialog.ShowDialog<bool>(owner);
    }
}
