using MangaReader.Application.Models;
using MangaReader.Domain.Enums;
using MangaReader.Infrastructure.Persistence;
using Xunit;

namespace MangaReader.Infrastructure.Tests;

public sealed class JsonReaderSettingsStoreTests : IDisposable
{
    private readonly string tempRoot = Path.Combine(Path.GetTempPath(), $"manga-reader-settings-tests-{Guid.NewGuid():N}");

    public JsonReaderSettingsStoreTests()
    {
        Directory.CreateDirectory(tempRoot);
    }

    [Fact]
    public async Task SaveAsync_ThenGetAsync_RestoresLastOpenedSourcePreferencesAndRecents()
    {
        var filePath = Path.Combine(tempRoot, JsonReaderSettingsStore.DefaultFileName);
        var store = new JsonReaderSettingsStore(filePath);
        var source = new ComicSource(ComicSourceKind.Cbz, "C:\\Comics\\Example.cbz");
        var settings = ReaderSettings.Default
            .WithPreferences(
                PageFitMode.FitToWidth,
                ReadingDirection.RightToLeft,
                ReadingViewMode.SinglePage,
                ReaderSettings.DefaultZoomPercentage,
                scrollSpeedPercentage: 150)
            .WithWindowPlacement(new WindowPlacement(
                width: 1400,
                height: 900,
                positionX: 120,
                positionY: 80,
                isMaximized: true))
            .WithLastOpenedSource(
                source,
                "Example",
                new DateTimeOffset(2026, 4, 22, 11, 0, 0, TimeSpan.Zero));

        await store.SaveAsync(settings, CancellationToken.None);

        var restored = await store.GetAsync(CancellationToken.None);

        Assert.NotNull(restored.LastOpenedSource);
        Assert.Equal(ComicSourceKind.Cbz, restored.LastOpenedSource.Kind);
        Assert.Equal("C:\\Comics\\Example.cbz", restored.LastOpenedSource.Location);
        Assert.Equal(PageFitMode.FitToWidth, restored.PageFitMode);
        Assert.Equal(ReadingDirection.RightToLeft, restored.ReadingDirection);
        Assert.Equal(150, restored.ScrollSpeedPercentage);
        Assert.NotNull(restored.WindowPlacement);
        Assert.Equal(1400, restored.WindowPlacement.Width);
        Assert.Equal(900, restored.WindowPlacement.Height);
        Assert.Equal(120, restored.WindowPlacement.PositionX);
        Assert.Equal(80, restored.WindowPlacement.PositionY);
        Assert.True(restored.WindowPlacement.IsMaximized);
        Assert.Single(restored.RecentComics);
        Assert.Equal("Example", restored.RecentComics[0].DisplayName);
    }

    [Fact]
    public async Task GetAsync_WhenFileDoesNotExist_ReturnsDefaultSettings()
    {
        var store = new JsonReaderSettingsStore(Path.Combine(tempRoot, "missing.json"));

        var settings = await store.GetAsync(CancellationToken.None);

        Assert.Null(settings.LastOpenedSource);
        Assert.Equal(PageFitMode.FitToScreen, settings.PageFitMode);
        Assert.Equal(ReadingDirection.LeftToRight, settings.ReadingDirection);
        Assert.Equal(ReaderSettings.DefaultScrollSpeedPercentage, settings.ScrollSpeedPercentage);
        Assert.Empty(settings.RecentComics);
    }

    [Fact]
    public async Task GetAsync_WhenJsonIsInvalid_ReturnsDefaultSettings()
    {
        var filePath = Path.Combine(tempRoot, JsonReaderSettingsStore.DefaultFileName);
        await File.WriteAllTextAsync(filePath, "{ invalid json", CancellationToken.None);
        var store = new JsonReaderSettingsStore(filePath);

        var settings = await store.GetAsync(CancellationToken.None);

        Assert.Null(settings.LastOpenedSource);
        Assert.Equal(PageFitMode.FitToScreen, settings.PageFitMode);
        Assert.Equal(ReaderSettings.DefaultScrollSpeedPercentage, settings.ScrollSpeedPercentage);
    }

    [Fact]
    public async Task GetAsync_WhenJsonHasInvalidSemanticValues_ReturnsSafeDefaultsAndSkipsBadRecents()
    {
        var filePath = Path.Combine(tempRoot, JsonReaderSettingsStore.DefaultFileName);
        await File.WriteAllTextAsync(
            filePath,
            """
            {
              "LastOpenedSource": { "Kind": 999, "Location": "" },
              "PageFitMode": 999,
              "ReadingDirection": 999,
              "ReadingViewMode": 999,
              "ZoomPercentage": -50,
              "ScrollSpeedPercentage": -10,
              "WindowPlacement": {
                "Width": -1,
                "Height": 0,
                "PositionX": null,
                "PositionY": null,
                "IsMaximized": true
              },
              "RecentComics": [
                { "Source": { "Kind": 0, "Location": "" }, "DisplayName": "", "LastOpenedAt": "2026-04-22T00:00:00+00:00" },
                { "Source": { "Kind": 0, "Location": "C:\\Comics\\Ok" }, "DisplayName": "Ok", "LastOpenedAt": "2026-04-22T00:00:00+00:00" }
              ]
            }
            """,
            CancellationToken.None);
        var store = new JsonReaderSettingsStore(filePath);

        var settings = await store.GetAsync(CancellationToken.None);

        Assert.Null(settings.LastOpenedSource);
        Assert.Equal(PageFitMode.FitToScreen, settings.PageFitMode);
        Assert.Equal(ReadingDirection.LeftToRight, settings.ReadingDirection);
        Assert.Equal(ReadingViewMode.SinglePage, settings.ReadingViewMode);
        Assert.Equal(ReaderSettings.DefaultZoomPercentage, settings.ZoomPercentage);
        Assert.Equal(ReaderSettings.DefaultScrollSpeedPercentage, settings.ScrollSpeedPercentage);
        Assert.NotNull(settings.WindowPlacement);
        Assert.Equal(WindowPlacement.DefaultWidth, settings.WindowPlacement.Width);
        Assert.Equal(WindowPlacement.DefaultHeight, settings.WindowPlacement.Height);
        Assert.True(settings.WindowPlacement.IsMaximized);
        Assert.Single(settings.RecentComics);
        Assert.Equal("Ok", settings.RecentComics[0].DisplayName);
    }

    [Fact]
    public async Task SaveWindowPlacementAsync_WhenNormal_RestoresNormalBoundsAndState()
    {
        var filePath = Path.Combine(tempRoot, JsonReaderSettingsStore.DefaultFileName);
        var store = new JsonReaderSettingsStore(filePath);
        var placement = new WindowPlacement(
            width: 1320,
            height: 740,
            positionX: 64,
            positionY: 48,
            isMaximized: false);

        await store.SaveWindowPlacementAsync(placement, CancellationToken.None);

        var restored = await store.GetAsync(CancellationToken.None);
        var startupPlacement = store.GetWindowPlacementSync();

        Assert.NotNull(restored.WindowPlacement);
        Assert.Equal(1320, restored.WindowPlacement.Width);
        Assert.Equal(740, restored.WindowPlacement.Height);
        Assert.Equal(64, restored.WindowPlacement.PositionX);
        Assert.Equal(48, restored.WindowPlacement.PositionY);
        Assert.False(restored.WindowPlacement.IsMaximized);
        Assert.NotNull(startupPlacement);
        Assert.Equal(restored.WindowPlacement.Width, startupPlacement.Width);
        Assert.Equal(restored.WindowPlacement.Height, startupPlacement.Height);
        Assert.Equal(restored.WindowPlacement.PositionX, startupPlacement.PositionX);
        Assert.Equal(restored.WindowPlacement.PositionY, startupPlacement.PositionY);
        Assert.Equal(restored.WindowPlacement.IsMaximized, startupPlacement.IsMaximized);
    }

    [Fact]
    public async Task SaveWindowPlacementAsync_WhenMaximized_PreservesProvidedNormalBounds()
    {
        var filePath = Path.Combine(tempRoot, JsonReaderSettingsStore.DefaultFileName);
        var store = new JsonReaderSettingsStore(filePath);
        var placement = new WindowPlacement(
            width: 1440,
            height: 860,
            positionX: 220,
            positionY: 140,
            isMaximized: true);

        await store.SaveWindowPlacementAsync(placement, CancellationToken.None);

        var restored = await store.GetAsync(CancellationToken.None);

        Assert.NotNull(restored.WindowPlacement);
        Assert.Equal(1440, restored.WindowPlacement.Width);
        Assert.Equal(860, restored.WindowPlacement.Height);
        Assert.Equal(220, restored.WindowPlacement.PositionX);
        Assert.Equal(140, restored.WindowPlacement.PositionY);
        Assert.True(restored.WindowPlacement.IsMaximized);
    }

    [Fact]
    public async Task GetWindowPlacementSync_WhenBoundsAreInvalid_ReturnsDefaultNormalBounds()
    {
        var filePath = Path.Combine(tempRoot, JsonReaderSettingsStore.DefaultFileName);
        await File.WriteAllTextAsync(
            filePath,
            """
            {
              "WindowPlacement": {
                "Width": 1,
                "Height": -100,
                "PositionX": null,
                "PositionY": null,
                "IsMaximized": true
              }
            }
            """,
            CancellationToken.None);
        var store = new JsonReaderSettingsStore(filePath);

        var placement = store.GetWindowPlacementSync();

        Assert.NotNull(placement);
        Assert.Equal(WindowPlacement.DefaultWidth, placement.Width);
        Assert.Equal(WindowPlacement.DefaultHeight, placement.Height);
        Assert.Null(placement.PositionX);
        Assert.Null(placement.PositionY);
        Assert.True(placement.IsMaximized);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempRoot))
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }
}

