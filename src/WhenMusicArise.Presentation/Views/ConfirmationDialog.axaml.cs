using Avalonia.Controls;
using Avalonia.Interactivity;
using WhenMusicArise.Presentation.ViewModels;

namespace WhenMusicArise.Presentation.Views;

public partial class ConfirmationDialog : Window
{
    public ConfirmationDialog()
        : this(new ConfirmationDialogViewModel(
            "Confirmar acción",
            "¿Deseas continuar?",
            "Continuar",
            "Cancelar"))
    {
    }

    public ConfirmationDialog(ConfirmationDialogViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void OnConfirmClick(object? sender, RoutedEventArgs e) => Close(true);

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}
