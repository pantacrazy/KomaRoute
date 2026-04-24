using MangaReader.Domain.Enums;

namespace MangaReader.Application.Models;

public sealed class ReaderSettings
{
    public const int DefaultMaxRecentComics = 10;
    public const int DefaultZoomPercentage = 100;
    public const int DefaultScrollSpeedPercentage = 100;

    public ReaderSettings(
        ComicSource? lastOpenedSource,
        PageFitMode pageFitMode,
        ReadingDirection readingDirection,
        ReadingViewMode readingViewMode,
        int zoomPercentage,
        int scrollSpeedPercentage,
        WindowPlacement? windowPlacement,
        IReadOnlyList<RecentComic> recentComics)
    {
        LastOpenedSource = lastOpenedSource;
        PageFitMode = pageFitMode;
        ReadingDirection = readingDirection;
        ReadingViewMode = readingViewMode;
        ZoomPercentage = NormalizeZoomPercentage(zoomPercentage);
        ScrollSpeedPercentage = NormalizeScrollSpeedPercentage(scrollSpeedPercentage);
        WindowPlacement = windowPlacement;
        RecentComics = recentComics
            .OrderByDescending(recentComic => recentComic.LastOpenedAt)
            .Take(DefaultMaxRecentComics)
            .ToArray();
    }

    public ComicSource? LastOpenedSource { get; }

    public PageFitMode PageFitMode { get; }

    public ReadingDirection ReadingDirection { get; }

    public ReadingViewMode ReadingViewMode { get; }

    public int ZoomPercentage { get; }

    public int ScrollSpeedPercentage { get; }

    public WindowPlacement? WindowPlacement { get; }

    public IReadOnlyList<RecentComic> RecentComics { get; }

    public static ReaderSettings Default { get; } = new(
        lastOpenedSource: null,
        pageFitMode: PageFitMode.FitToScreen,
        readingDirection: ReadingDirection.LeftToRight,
        readingViewMode: ReadingViewMode.SinglePage,
        zoomPercentage: DefaultZoomPercentage,
        scrollSpeedPercentage: DefaultScrollSpeedPercentage,
        windowPlacement: null,
        recentComics: Array.Empty<RecentComic>());

    public ReaderSettings WithLastOpenedSource(
        ComicSource source,
        string displayName,
        DateTimeOffset openedAt)
    {
        var updatedRecentComics = RecentComics
            .Where(recentComic => !IsSameSource(recentComic.Source, source))
            .Prepend(new RecentComic(source, displayName, openedAt))
            .ToArray();

        return new ReaderSettings(
            source,
            PageFitMode,
            ReadingDirection,
            ReadingViewMode,
            ZoomPercentage,
            ScrollSpeedPercentage,
            WindowPlacement,
            updatedRecentComics);
    }

    public ReaderSettings WithPreferences(PageFitMode pageFitMode, ReadingDirection readingDirection)
    {
        return WithPreferences(
            pageFitMode,
            readingDirection,
            ReadingViewMode,
            ZoomPercentage,
            ScrollSpeedPercentage);
    }

    public ReaderSettings WithPreferences(
        PageFitMode pageFitMode,
        ReadingDirection readingDirection,
        ReadingViewMode readingViewMode,
        int zoomPercentage)
    {
        return WithPreferences(
            pageFitMode,
            readingDirection,
            readingViewMode,
            zoomPercentage,
            ScrollSpeedPercentage);
    }

    public ReaderSettings WithPreferences(
        PageFitMode pageFitMode,
        ReadingDirection readingDirection,
        ReadingViewMode readingViewMode,
        int zoomPercentage,
        int scrollSpeedPercentage)
    {
        return new ReaderSettings(
            LastOpenedSource,
            pageFitMode,
            readingDirection,
            readingViewMode,
            zoomPercentage,
            scrollSpeedPercentage,
            WindowPlacement,
            RecentComics);
    }

    public ReaderSettings WithWindowPlacement(WindowPlacement windowPlacement)
    {
        return new ReaderSettings(
            LastOpenedSource,
            PageFitMode,
            ReadingDirection,
            ReadingViewMode,
            ZoomPercentage,
            ScrollSpeedPercentage,
            windowPlacement,
            RecentComics);
    }

    private static bool IsSameSource(ComicSource left, ComicSource right)
    {
        return left.Kind == right.Kind
            && string.Equals(left.Location, right.Location, StringComparison.OrdinalIgnoreCase);
    }

    private static int NormalizeZoomPercentage(int zoomPercentage)
    {
        return zoomPercentage <= 0 ? DefaultZoomPercentage : zoomPercentage;
    }

    private static int NormalizeScrollSpeedPercentage(int scrollSpeedPercentage)
    {
        return scrollSpeedPercentage <= 0 ? DefaultScrollSpeedPercentage : scrollSpeedPercentage;
    }

}
