using Avalonia.Controls;

namespace MangaReader.Presentation.Avalonia.Services;

public sealed class AvaloniaFullscreenService : IFullscreenService
{
    private readonly Window window;
    private WindowState previousWindowState = WindowState.Normal;

    public AvaloniaFullscreenService(Window window)
    {
        this.window = window;
    }

    public bool IsFullscreen => window.WindowState == WindowState.FullScreen;

    public void ToggleFullscreen()
    {
        if (window.WindowState == WindowState.FullScreen)
        {
            window.WindowState = previousWindowState == WindowState.FullScreen
                ? WindowState.Normal
                : previousWindowState;
            return;
        }

        previousWindowState = window.WindowState;
        window.WindowState = WindowState.FullScreen;
    }
}
