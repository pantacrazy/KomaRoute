using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;
using MangaReader.Application.UseCases.Settings;
using MangaReader.Domain.Enums;
using Xunit;

namespace MangaReader.Application.Tests;

public sealed class ReaderSettingsUseCaseTests
{
    [Fact]
    public void WindowPlacement_NormalAliasesRepresentSavedNormalBounds()
    {
        var placement = new WindowPlacement(
            width: 1280,
            height: 720,
            positionX: 32,
            positionY: 64,
            isMaximized: true);

        Assert.Equal(placement.Width, placement.NormalWidth);
        Assert.Equal(placement.Height, placement.NormalHeight);
        Assert.Equal(placement.PositionX, placement.NormalX);
        Assert.Equal(placement.PositionY, placement.NormalY);
        Assert.True(placement.IsMaximized);
    }

    [Fact]
    public async Task RecordOpenedComic_AddsLastOpenedSourceAndRecent()
    {
        var store = new InMemoryReaderSettingsStore();
        var useCase = new RecordOpenedComicUseCase(store);
        var source = new ComicSource(ComicSourceKind.Folder, "C:\\Comics\\Folder");

        await useCase.ExecuteAsync(source, "Folder", CancellationToken.None);

        var settings = await store.GetAsync(CancellationToken.None);
        Assert.NotNull(settings.LastOpenedSource);
        Assert.Equal(source.Location, settings.LastOpenedSource.Location);
        Assert.Single(settings.RecentComics);
        Assert.Equal("Folder", settings.RecentComics[0].DisplayName);
    }

    [Fact]
    public async Task SaveReaderPreferences_UpdatesPreferencesWithoutDroppingLastOpenedSource()
    {
        var store = new InMemoryReaderSettingsStore(
            ReaderSettings.Default.WithLastOpenedSource(
                new ComicSource(ComicSourceKind.Cbz, "C:\\Comics\\Example.cbz"),
                "Example",
                DateTimeOffset.UtcNow));
        var useCase = new SaveReaderPreferencesUseCase(store);

        await useCase.ExecuteAsync(
            PageFitMode.FitToWidth,
            ReadingDirection.RightToLeft,
            CancellationToken.None);

        var settings = await store.GetAsync(CancellationToken.None);
        Assert.NotNull(settings.LastOpenedSource);
        Assert.Equal(PageFitMode.FitToWidth, settings.PageFitMode);
        Assert.Equal(ReadingDirection.RightToLeft, settings.ReadingDirection);
        Assert.Equal(ReaderSettings.DefaultScrollSpeedPercentage, settings.ScrollSpeedPercentage);
    }

    [Fact]
    public async Task SaveWindowPlacement_UpdatesPlacementWithoutDroppingReaderPreferences()
    {
        var store = new InMemoryReaderSettingsStore(
            ReaderSettings.Default.WithPreferences(
                PageFitMode.FitToWidth,
                ReadingDirection.RightToLeft,
                ReadingViewMode.ContinuousVertical,
                zoomPercentage: 125,
                scrollSpeedPercentage: 150));
        var useCase = new SaveWindowPlacementUseCase(store);

        await useCase.ExecuteAsync(
            new WindowPlacement(
                width: 1366,
                height: 768,
                positionX: 40,
                positionY: 60,
                isMaximized: true),
            CancellationToken.None);

        var settings = await store.GetAsync(CancellationToken.None);
        Assert.Equal(PageFitMode.FitToWidth, settings.PageFitMode);
        Assert.Equal(ReadingDirection.RightToLeft, settings.ReadingDirection);
        Assert.Equal(ReadingViewMode.ContinuousVertical, settings.ReadingViewMode);
        Assert.Equal(125, settings.ZoomPercentage);
        Assert.Equal(150, settings.ScrollSpeedPercentage);
        Assert.NotNull(settings.WindowPlacement);
        Assert.Equal(1366, settings.WindowPlacement.Width);
        Assert.Equal(768, settings.WindowPlacement.Height);
        Assert.Equal(40, settings.WindowPlacement.PositionX);
        Assert.Equal(60, settings.WindowPlacement.PositionY);
        Assert.True(settings.WindowPlacement.IsMaximized);
    }

    private sealed class InMemoryReaderSettingsStore : IReaderSettingsStore
    {
        private ReaderSettings settings;
        private WindowPlacement? windowPlacement;

        public InMemoryReaderSettingsStore()
            : this(ReaderSettings.Default)
        {
        }

        public InMemoryReaderSettingsStore(ReaderSettings settings)
        {
            this.settings = settings;
        }

        public Task<ReaderSettings> GetAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(settings);
        }

        public Task SaveAsync(ReaderSettings settings, CancellationToken cancellationToken)
        {
            this.settings = settings;
            return Task.CompletedTask;
        }

        public Task SaveWindowPlacementAsync(WindowPlacement placement, CancellationToken cancellationToken)
        {
            windowPlacement = placement;
            return Task.CompletedTask;
        }

        public WindowPlacement? GetWindowPlacementSync()
        {
            return windowPlacement;
        }
    }
}
