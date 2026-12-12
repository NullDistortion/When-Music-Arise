using Avalonia.Controls;
using WhenMusicArise.Presentation.Services;
using WhenMusicArise.Presentation.ViewModels;

namespace WhenMusicArise.Presentation.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(
        MainWindowViewModel viewModel,
        ThemeApplicatorService themeApplicator)
        : this()
    {
        DataContext = viewModel;
        themeApplicator.AttachWindow(this);
        Opened += async (_, _) => await viewModel.InitializeAsync();
    }
}
