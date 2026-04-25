using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MangaReader.Application.Models;
using MangaReader.Infrastructure.Persistence;
using MangaReader.Presentation.Avalonia.Services;
using MangaReader.Presentation.Avalonia.ViewModels;

namespace MangaReader.Presentation.Avalonia;

public sealed partial class App : global::Avalonia.Application
{
    private static string? _pendingFilePath;

    public static void SetPendingFilePath(string? filePath)
    {
        _pendingFilePath = filePath;
    }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Read placement BEFORE creating MainWindow to avoid visual jump
            var settingsStore = new JsonReaderSettingsStore();
            var startupPlacement = settingsStore.GetWindowPlacementSync();
            Console.WriteLine($"[{Program.ElapsedMs}ms] [App] Read startupPlacement: {startupPlacement?.IsMaximized ?? false}, Size={startupPlacement?.Width}x{startupPlacement?.Height}");

            var mainWindow = new MainWindow(startupPlacement);
            Console.WriteLine($"[{Program.ElapsedMs}ms] [App] MainWindow created with startupPlacement");
            desktop.MainWindow = mainWindow;

            // Process pending file path from command line
            if (!string.IsNullOrEmpty(_pendingFilePath))
            {
                var viewModel = mainWindow.DataContext as ReaderViewModel;
                if (viewModel is not null)
                {
                    // Schedule opening after the view model is fully initialized
                    mainWindow.Opened += async (sender, e) =>
                    {
                        try
                        {
                            var path = _pendingFilePath;
                            _pendingFilePath = null;

                            if (File.Exists(path))
                            {
                                var extension = Path.GetExtension(path).ToLowerInvariant();
                                var sourceKind = extension switch
                                {
                                    ".cbz" or ".cbr" or ".zip" => ComicSourceKind.Cbz,
                                    ".folder" or "" when Directory.Exists(path) => ComicSourceKind.Folder,
                                    _ => (ComicSourceKind?)null
                                };

                                if (sourceKind.HasValue)
                                {
                                    var source = new ComicSource(sourceKind.Value, path);
                                    await viewModel.OpenSourceAsync(source);
                                }
                            }
                        }
                        catch
                        {
                            // Ignore errors when opening from command line
                        }
                    };
                }
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}