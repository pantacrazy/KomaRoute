using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using MangaReader.Application.Models;
using MangaReader.Application.UseCases.Settings;
using MangaReader.Infrastructure.Persistence;
using MangaReader.Presentation.Avalonia.Services;

namespace MangaReader.Presentation.Avalonia;

public sealed partial class MainWindow : Window
{
    private readonly MainWindowPlacementService placementService;

    public MainWindow()
        : this(null)
    {
    }

    public MainWindow(WindowPlacement? startupPlacement)
    {
        InitializeComponent();

        var settingsStore = new JsonReaderSettingsStore();
        placementService = new MainWindowPlacementService(
            this,
            new SaveReaderSettingsUseCase(settingsStore),
            startupPlacement,
            settingsStore.FilePath);

        LogPlacement($"constructor startupPlacement={FormatPlacement(startupPlacement)}");
        ApplyStartupPlacement(startupPlacement);
        DataContext = ReaderCompositionRoot.CreateViewModel(this, settingsStore);
    }

    private void ApplyStartupPlacement(WindowPlacement? placement)
    {
        var normalPlacement = ResolveVisibleNormalPlacement(placement);
        ApplyNormalRestoreBounds(normalPlacement);

        if (placement?.IsMaximized == true)
        {
            LogPlacement("applying WindowState.Maximized after normal restore bounds");
            WindowState = WindowState.Maximized;
        }
    }

    private void ApplyNormalRestoreBounds(WindowPlacement placement)
    {
        LogPlacement($"applying normal bounds {FormatPlacement(placement)}");
        Width = placement.Width;
        Height = placement.Height;

        if (placement.PositionX is not null && placement.PositionY is not null)
        {
            Position = new PixelPoint(
                (int)Math.Round(placement.PositionX.Value),
                (int)Math.Round(placement.PositionY.Value));
            return;
        }

        WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }

    private WindowPlacement ResolveVisibleNormalPlacement(WindowPlacement? placement)
    {
        if (placement is null || !HasReasonableNormalSize(placement) || !IsPositionVisible(placement))
        {
            return new WindowPlacement(
                WindowPlacement.DefaultWidth,
                WindowPlacement.DefaultHeight,
                null,
                null,
                isMaximized: false);
        }

        return new WindowPlacement(
            placement.Width,
            placement.Height,
            placement.PositionX,
            placement.PositionY,
            isMaximized: false);
    }

    private static bool HasReasonableNormalSize(WindowPlacement placement)
    {
        return double.IsFinite(placement.Width)
            && double.IsFinite(placement.Height)
            && placement.Width >= WindowPlacement.MinimumWidth
            && placement.Height >= WindowPlacement.MinimumHeight;
    }

    private bool IsPositionVisible(WindowPlacement placement)
    {
        if (placement.PositionX is null || placement.PositionY is null)
        {
            return true;
        }

        var screens = Screens.All;
        if (screens.Count == 0)
        {
            return false;
        }

        var point = new PixelPoint(
            (int)Math.Round(placement.PositionX.Value),
            (int)Math.Round(placement.PositionY.Value));

        return Screens.ScreenFromPoint(point) is not null;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private static string FormatPlacement(WindowPlacement? placement)
    {
        return placement is null
            ? "<null>"
            : $"Width={placement.Width}, Height={placement.Height}, X={placement.PositionX}, Y={placement.PositionY}, Maximized={placement.IsMaximized}";
    }

    private static void LogPlacement(string message)
    {
        PlacementDebugLog.Write("MainWindow", message);
    }
}
