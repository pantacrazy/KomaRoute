using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using MangaReader.Application.UseCases.Settings;
using MangaReader.Infrastructure.Persistence;
using MangaReader.Presentation.Avalonia.Services;

namespace MangaReader.Presentation.Avalonia;

public sealed partial class MainWindow : Window
{
    private readonly MainWindowPlacementService windowPlacementService;

    public MainWindow()
    {
        InitializeComponent();
        var settingsStore = new JsonReaderSettingsStore();
        windowPlacementService = new MainWindowPlacementService(
            this,
            new GetReaderSettingsUseCase(settingsStore),
            new SaveWindowPlacementUseCase(settingsStore));
        DataContext = ReaderCompositionRoot.CreateViewModel(this, settingsStore);
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
