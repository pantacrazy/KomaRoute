namespace MangaReader.Presentation.Avalonia.Services;

public interface IReaderViewportController
{
    bool CanScrollSinglePageUp { get; }

    bool CanScrollSinglePageDown { get; }

    double SinglePageViewportWidth { get; }

    double SinglePageViewportHeight { get; }

    double ContinuousViewportWidth { get; }

    void ResetSinglePageScroll();

    void RestoreSinglePageScrollToBottom();

    void ScrollSinglePageBy(double deltaY);

    ContinuousViewportPosition? CaptureContinuousViewportPosition();

    void RestoreContinuousViewportPosition(ContinuousViewportPosition position);
}
