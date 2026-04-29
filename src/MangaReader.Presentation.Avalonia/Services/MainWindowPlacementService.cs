using Avalonia;
using Avalonia.Controls;
using MangaReader.Application.Models;
using MangaReader.Application.UseCases.Settings;

namespace MangaReader.Presentation.Avalonia.Services;

public sealed class MainWindowPlacementService
{
    private readonly Window window;
    private readonly SaveReaderSettingsUseCase? saveUseCase;
    private readonly string? settingsFilePath;
    private WindowPlacement? lastNormalPlacement;
    private PixelPoint? lastNormalPosition;

    public MainWindowPlacementService(
        Window window,
        SaveReaderSettingsUseCase? saveUseCase = null,
        WindowPlacement? initialNormalPlacement = null,
        string? settingsFilePath = null)
    {
        this.window = window;
        this.saveUseCase = saveUseCase;
        this.settingsFilePath = settingsFilePath;
        lastNormalPlacement = initialNormalPlacement is null
            ? null
            : AsNormalPlacement(initialNormalPlacement);
        lastNormalPosition = TryGetPosition(initialNormalPlacement);
        LogPlacement($"created settingsPath='{settingsFilePath}', initial={FormatPlacement(initialNormalPlacement)}, state={window.WindowState}");

        // Only attach event handlers, do NOT apply placement here
        window.PositionChanged += OnPositionChanged;
        window.Resized += OnResized;
        window.PropertyChanged += OnWindowPropertyChanged;
        window.Closing += OnClosing;
    }

    private void OnPositionChanged(object? sender, PixelPointEventArgs e)
    {
        LogPlacement($"PositionChanged point={e.Point}, state={window.WindowState}, client={window.ClientSize}, window.Position={window.Position}");
        RememberNormalPlacement(e.Point);
    }

    private void OnResized(object? sender, WindowResizedEventArgs e)
    {
        LogPlacement($"Resized client={e.ClientSize}, state={window.WindowState}, cachedPosition={lastNormalPosition}, window.Position={window.Position}");
        RememberNormalPlacement(e.ClientSize);
    }

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Window.WindowStateProperty
            || e.Property == Window.WidthProperty
            || e.Property == Window.HeightProperty)
        {
            LogPlacement($"PropertyChanged {e.Property.Name}: {e.OldValue} -> {e.NewValue}, state={window.WindowState}, client={window.ClientSize}, cachedPosition={lastNormalPosition}, window.Position={window.Position}");
            RememberNormalPlacement();
        }
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        var placement = Capture(window.WindowState == WindowState.Maximized);
        LogPlacement($"Closing save settingsPath='{settingsFilePath}', placement={FormatPlacement(placement)}");
        SavePlacementSynchronously(placement);
    }

    private void SavePlacementSynchronously(WindowPlacement placement)
    {
        if (saveUseCase is null)
        {
            LogPlacement($"skip save: saveUseCase is null, placement={FormatPlacement(placement)}");
            return;
        }

        try
        {
            LogPlacement($"save start settingsPath='{settingsFilePath}', placement={FormatPlacement(placement)}");
            Task.Run(() => saveUseCase.ExecuteAsync(placement, CancellationToken.None))
                .GetAwaiter()
                .GetResult();
            LogPlacement($"save success settingsPath='{settingsFilePath}', placement={FormatPlacement(placement)}");
        }
        catch (Exception exception)
        {
            LogPlacement($"save failed settingsPath='{settingsFilePath}', placement={FormatPlacement(placement)}, error={exception.GetType().Name}: {exception.Message}");
            // Closing must remain reliable even if local settings cannot be saved.
        }
    }

    private static WindowPlacement AsNormalPlacement(WindowPlacement placement)
    {
        return new WindowPlacement(
            placement.Width,
            placement.Height,
            placement.PositionX,
            placement.PositionY,
            isMaximized: false);
    }

    private static PixelPoint? TryGetPosition(WindowPlacement? placement)
    {
        if (placement?.PositionX is null || placement.PositionY is null)
        {
            return null;
        }

        return new PixelPoint(
            (int)Math.Round(placement.PositionX.Value),
            (int)Math.Round(placement.PositionY.Value));
    }

    private void RememberNormalPlacement()
    {
        if (window.WindowState is WindowState.Normal)
        {
            lastNormalPlacement = CaptureCurrentNormalPlacement();
            LogPlacement($"remember normal from current window placement={FormatPlacement(lastNormalPlacement)}");
        }
        else if (window.WindowState is WindowState.Maximized)
        {
            LogPlacement($"remember maximized with last normal placement={FormatPlacement(lastNormalPlacement)}");
        }
        else
        {
            LogPlacement($"skip remember current: unsupported state={window.WindowState}");
        }
    }

    private void RememberNormalPlacement(PixelPoint position)
    {
        if (window.WindowState is WindowState.Normal)
        {
            lastNormalPosition = position;
            lastNormalPlacement = CaptureCurrentNormalPlacement(window.ClientSize, position);
            LogPlacement($"remember normal from PositionChanged placement={FormatPlacement(lastNormalPlacement)}");
        }
        else
        {
            LogPlacement($"skip PositionChanged save because state={window.WindowState}");
        }
    }

    private void RememberNormalPlacement(Size clientSize)
    {
        if (window.WindowState is WindowState.Normal)
        {
            lastNormalPlacement = CaptureCurrentNormalPlacement(clientSize);
            LogPlacement($"remember normal from Resized placement={FormatPlacement(lastNormalPlacement)}");
        }
        else
        {
            LogPlacement($"skip Resized save because state={window.WindowState}");
        }
    }

    private WindowPlacement CaptureCurrentNormalPlacement()
    {
        return CaptureCurrentNormalPlacement(window.ClientSize);
    }

    private WindowPlacement Capture(bool isMaximized)
    {
        var normalPlacement = isMaximized
            ? lastNormalPlacement
            : CaptureCurrentNormalPlacement();

        return new WindowPlacement(
            normalPlacement?.Width ?? WindowPlacement.DefaultWidth,
            normalPlacement?.Height ?? WindowPlacement.DefaultHeight,
            normalPlacement?.PositionX,
            normalPlacement?.PositionY,
            isMaximized);
    }

    private WindowPlacement CaptureCurrentNormalPlacement(Size clientSize)
    {
        return CaptureCurrentNormalPlacement(clientSize, lastNormalPosition ?? window.Position);
    }

    private WindowPlacement CaptureCurrentNormalPlacement(Size clientSize, PixelPoint position)
    {
        var width = double.IsFinite(clientSize.Width) && clientSize.Width > 0
            ? clientSize.Width
            : double.IsFinite(window.Width) && window.Width > 0
                ? window.Width
                : WindowPlacement.DefaultWidth;
        var height = double.IsFinite(clientSize.Height) && clientSize.Height > 0
            ? clientSize.Height
            : double.IsFinite(window.Height) && window.Height > 0
                ? window.Height
                : WindowPlacement.DefaultHeight;

        return new WindowPlacement(
            width,
            height,
            position.X,
            position.Y,
            isMaximized: false);
    }

    private static string FormatPlacement(WindowPlacement? placement)
    {
        return placement is null
            ? "<null>"
            : $"Width={placement.Width}, Height={placement.Height}, X={placement.PositionX}, Y={placement.PositionY}, Maximized={placement.IsMaximized}";
    }

    private static void LogPlacement(string message)
    {
        PlacementDebugLog.Write("Service", message);
    }
}
