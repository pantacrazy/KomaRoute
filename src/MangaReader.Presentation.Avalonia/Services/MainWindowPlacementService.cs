using Avalonia;
using Avalonia.Controls;
using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;
using MangaReader.Application.UseCases.Settings;

namespace MangaReader.Presentation.Avalonia.Services;

public sealed class MainWindowPlacementService
{
    private readonly Window window;
    private readonly IReaderSettingsStore settingsStore;
    private readonly SaveReaderSettingsUseCase? saveUseCase;
    private WindowPlacement? lastNormalPlacement;

    public MainWindowPlacementService(
        Window window,
        IReaderSettingsStore settingsStore,
        SaveReaderSettingsUseCase? saveUseCase = null)
    {
        this.window = window;
        this.settingsStore = settingsStore;
        this.saveUseCase = saveUseCase;

        // Only attach event handlers, do NOT apply placement here
        window.PositionChanged += OnPositionChanged;
        window.Resized += OnResized;
        window.PropertyChanged += OnWindowPropertyChanged;
        window.Closed += OnClosed;
}

    /// <summary>
    /// Applies window placement BEFORE the window is visible.
    /// This must be called in the MainWindow constructor, after InitializeComponent().
    /// </summary>
    public void ApplyInitialPlacement()
    {
        try
        {
            var placement = settingsStore.GetWindowPlacementSync();
            if (placement is null)
            {
                // No saved placement: use defaults
                window.Width = WindowPlacement.DefaultWidth;
                window.Height = WindowPlacement.DefaultHeight;
                return;
            }

            Apply(placement, isInitial: true);
        }
        catch
        {
            // Window placement is convenience state; invalid/corrupt settings must not block app startup.
        }
    }

    private void Apply(WindowPlacement placement, bool isInitial)
    {
        var safePlacement = ClampToVisibleArea(placement);

        if (safePlacement.IsMaximized)
        {
            // For maximized: ONLY set WindowState
            // Do NOT set Width/Height - let Windows calculate fullscreen size
            // This avoids the visual "jump" from XAML size to maximized size
            if (!isInitial)
            {
                window.Width = safePlacement.Width;
                window.Height = safePlacement.Height;
            }
            window.WindowState = WindowState.Maximized;
        }
        else
        {
            // For normal: apply size
            // Use saved size or defaults if invalid
            var width = double.IsFinite(safePlacement.Width) && safePlacement.Width >= WindowPlacement.MinimumWidth
                ? safePlacement.Width
                : WindowPlacement.DefaultWidth;
            var height = double.IsFinite(safePlacement.Height) && safePlacement.Height >= WindowPlacement.MinimumHeight
                ? safePlacement.Height
                : WindowPlacement.DefaultHeight;

            window.Width = width;
            window.Height = height;

            if (safePlacement.PositionX is not null && safePlacement.PositionY is not null)
            {
                window.Position = new PixelPoint(
                    (int)Math.Round(safePlacement.PositionX.Value),
                    (int)Math.Round(safePlacement.PositionY.Value));
            }
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (saveUseCase is null)
        {
            return;
        }

        try
        {
            var placement = Capture();
            Task.Run(() => saveUseCase.ExecuteAsync(placement, CancellationToken.None))
                .GetAwaiter()
                .GetResult();
        }
        catch
        {
            // Closing must remain reliable even if local settings cannot be saved.
        }
    }

    private void OnPositionChanged(object? sender, PixelPointEventArgs e)
    {
        RememberNormalPlacement();
    }

    private void OnResized(object? sender, WindowResizedEventArgs e)
    {
        RememberNormalPlacement(e.ClientSize);
    }

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Window.WindowStateProperty
            || e.Property == Window.WidthProperty
            || e.Property == Window.HeightProperty)
        {
            RememberNormalPlacement();
        }
    }

    private WindowPlacement Capture()
    {
        var isMaximized = window.WindowState == WindowState.Maximized;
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

    private void RememberNormalPlacement()
    {
        if (window.WindowState is WindowState.Normal)
        {
            lastNormalPlacement = CaptureCurrentNormalPlacement();
        }
    }

    private void RememberNormalPlacement(Size clientSize)
    {
        if (window.WindowState is WindowState.Normal)
        {
            lastNormalPlacement = CaptureCurrentNormalPlacement(clientSize);
        }
    }

    private WindowPlacement CaptureCurrentNormalPlacement()
    {
        return CaptureCurrentNormalPlacement(window.ClientSize);
    }

    private WindowPlacement CaptureCurrentNormalPlacement(Size clientSize)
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
            window.Position.X,
            window.Position.Y,
            isMaximized: false);
    }

    private WindowPlacement ClampToVisibleArea(WindowPlacement placement)
    {
        var screen = TryFindScreen(placement);
        if (screen is null)
        {
            return new WindowPlacement(
                WindowPlacement.DefaultWidth,
                WindowPlacement.DefaultHeight,
                null,
                null,
                placement.IsMaximized);
        }

        var workingArea = screen.WorkingArea;
        var width = Math.Min(placement.Width, Math.Max(WindowPlacement.MinimumWidth, workingArea.Width));
        var height = Math.Min(placement.Height, Math.Max(WindowPlacement.MinimumHeight, workingArea.Height));

        var x = placement.PositionX ?? workingArea.X + Math.Max(0, (workingArea.Width - width) / 2);
        var y = placement.PositionY ?? workingArea.Y + Math.Max(0, (workingArea.Height - height) / 2);

        x = Math.Clamp(x, workingArea.X, Math.Max(workingArea.X, workingArea.Right - width));
        y = Math.Clamp(y, workingArea.Y, Math.Max(workingArea.Y, workingArea.Bottom - height));

        return new WindowPlacement(width, height, x, y, placement.IsMaximized);
    }

    private global::Avalonia.Platform.Screen? TryFindScreen(WindowPlacement placement)
    {
        var screens = window.Screens.All;
        if (screens.Count == 0)
        {
            return null;
        }

        if (placement.PositionX is not null && placement.PositionY is not null)
        {
            var point = new PixelPoint(
                (int)Math.Round(placement.PositionX.Value),
                (int)Math.Round(placement.PositionY.Value));
            return window.Screens.ScreenFromPoint(point) ?? screens.FirstOrDefault();
        }

        return window.Screens.ScreenFromWindow(window) ?? screens.FirstOrDefault();
    }
}