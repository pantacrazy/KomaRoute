namespace MangaReader.Presentation.Avalonia.Services;

public interface IFullscreenService
{
    bool IsFullscreen { get; }

    void ToggleFullscreen();
}
