using System.Text;
using System.Runtime.CompilerServices;
using Avalonia.Media.Imaging;
using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;
using MangaReader.Application.UseCases;
using MangaReader.Application.UseCases.Settings;
using MangaReader.Domain.Entities;
using MangaReader.Domain.Enums;
using MangaReader.Domain.ValueObjects;
using MangaReader.Presentation.Avalonia.Services;
using MangaReader.Presentation.Avalonia.ViewModels;
using Xunit;

namespace MangaReader.Presentation.Avalonia.Tests;

public sealed class ReaderViewModelHardeningTests
{
    [Fact]
    public async Task GoNextAsync_WhenTargetPageLoadFails_DoesNotCommitNavigationState()
    {
        var harness = ReaderHarness.Create(pageCount: 2, failPageIds: new HashSet<string> { "page-1" });
        await harness.ViewModel.OpenSourceAsync(harness.Source);
        await harness.ViewModel.GoNextAsync();

        Assert.Equal(1, harness.ViewModel.CurrentPageNumber);
        Assert.Equal("Test Comic", harness.ViewModel.ComicTitle);
        Assert.True(harness.ViewModel.CanGoNext);
        Assert.NotNull(harness.ViewModel.CurrentPageImage);
        Assert.Contains("No se pudo cargar", harness.ViewModel.ErrorMessage);
    }

    [Fact]
    public async Task OpenSourceAsync_WhenNewComicFirstPageLoadFails_KeepsPreviousCommittedComic()
    {
        var validSource = new ComicSource(ComicSourceKind.Folder, "valid");
        var invalidSource = new ComicSource(ComicSourceKind.Folder, "invalid");
        var validComic = ReaderHarness.CreateComicBook("valid-comic", "Valid Comic", pageCount: 1);
        var invalidComic = ReaderHarness.CreateComicBook("invalid-comic", "Invalid Comic", pageCount: 1, pageIdPrefix: "invalid-page");
        var harness = ReaderHarness.Create(
            comicsByLocation: new Dictionary<string, ComicBook>
            {
                [validSource.Location] = validComic,
                [invalidSource.Location] = invalidComic
            },
            source: validSource,
            failPageIds: new HashSet<string> { "invalid-page-0" });

        await harness.ViewModel.OpenSourceAsync(validSource);
        var committedImage = harness.ViewModel.CurrentPageImage;

        await harness.ViewModel.OpenSourceAsync(invalidSource);

        Assert.Equal("Valid Comic", harness.ViewModel.ComicTitle);
        Assert.Equal(1, harness.ViewModel.CurrentPageNumber);
        Assert.Same(committedImage, harness.ViewModel.CurrentPageImage);
        Assert.Contains("No se pudo abrir", harness.ViewModel.ErrorMessage);
    }

    [Fact]
    public async Task ChangeReadingViewModeAsync_WhenContinuousPageLoadFails_RollsBackAndCleansPartialPages()
    {
        var harness = ReaderHarness.Create(pageCount: 3, failPageIds: new HashSet<string> { "page-1" });
        await harness.ViewModel.OpenSourceAsync(harness.Source);

        await harness.ViewModel.ChangeReadingViewModeAsync(ReadingViewMode.ContinuousVertical);

        Assert.True(harness.ViewModel.IsSinglePage);
        Assert.Empty(harness.ViewModel.ContinuousPages);
        Assert.Equal(1, harness.ViewModel.CurrentPageNumber);
        Assert.Contains("No se pudo cambiar", harness.ViewModel.ErrorMessage);
    }

    [Fact]
    public async Task ChangeReadingViewModeAsync_WhenContinuousModeStarts_LoadsOnlyInitialWindow()
    {
        var harness = ReaderHarness.Create(pageCount: 8, continuousWindowRadius: 1);
        await harness.ViewModel.OpenSourceAsync(harness.Source);

        await harness.ViewModel.ChangeReadingViewModeAsync(ReadingViewMode.ContinuousVertical);

        Assert.True(harness.ViewModel.IsContinuousVertical);
        Assert.Equal(8, harness.ViewModel.ContinuousPages.Count);
        Assert.Equal(2, harness.ViewModel.ContinuousPages.Count(page => page.IsLoaded));
        Assert.Null(harness.ViewModel.ErrorMessage);
    }

    [Fact]
    public async Task ChangeReadingViewModeAsync_WhenContinuousModeStarts_LoadsVisiblePageBeforeNeighbors()
    {
        var loader = new RecordingPageImageLoader();
        var harness = ReaderHarness.Create(pageCount: 5, continuousWindowRadius: 2, pageImageLoader: loader);
        await harness.ViewModel.OpenSourceAsync(harness.Source);
        await harness.ViewModel.GoNextAsync();
        await harness.ViewModel.GoNextAsync();
        loader.LoadedPageIds.Clear();

        await harness.ViewModel.ChangeReadingViewModeAsync(ReadingViewMode.ContinuousVertical);

        Assert.Equal(
            new[] { "page-2", "page-1", "page-3", "page-0", "page-4" },
            loader.LoadedPageIds);
    }

    [Fact]
    public async Task ChangeZoomByWheelAsync_WhenContinuousModeIsActive_RestoresCapturedViewport()
    {
        var viewportController = new FixedViewportController(new ContinuousViewportPosition(1, 0.25));
        var harness = ReaderHarness.Create(pageCount: 3);
        harness.ViewModel.SetViewportController(viewportController);

        await harness.ViewModel.OpenSourceAsync(harness.Source);
        await harness.ViewModel.ChangeReadingViewModeAsync(ReadingViewMode.ContinuousVertical);
        viewportController.RestoredContinuousPositions.Clear();

        await harness.ViewModel.ChangeZoomByWheelAsync(1);

        var restoredPosition = Assert.Single(viewportController.RestoredContinuousPositions);
        Assert.Equal(1, restoredPosition.ZeroBasedPageIndex);
        Assert.Equal(0.25, restoredPosition.RelativeOffset);
    }

    [Fact]
    public async Task OpenSourceAsync_WhenOlderOperationCompletesAfterNewer_DoesNotCommitStaleState()
    {
        var slowSource = new ComicSource(ComicSourceKind.Folder, "slow");
        var fastSource = new ComicSource(ComicSourceKind.Folder, "fast");
        var loader = new BlockingPageImageLoader("slow-page-0");
        var harness = ReaderHarness.Create(
            comicsByLocation: new Dictionary<string, ComicBook>
            {
                [slowSource.Location] = ReaderHarness.CreateComicBook("slow-comic", "Slow Comic", pageCount: 1, pageIdPrefix: "slow-page"),
                [fastSource.Location] = ReaderHarness.CreateComicBook("fast-comic", "Fast Comic", pageCount: 1, pageIdPrefix: "fast-page")
            },
            source: slowSource,
            pageImageLoader: loader);

        var slowOpen = harness.ViewModel.OpenSourceAsync(slowSource);
        await loader.WaitUntilBlockedAsync();

        var fastOpen = harness.ViewModel.OpenSourceAsync(fastSource);
        loader.Release();
        await Task.WhenAll(slowOpen, fastOpen);

        Assert.Equal("Fast Comic", harness.ViewModel.ComicTitle);
        Assert.Equal(1, harness.ViewModel.CurrentPageNumber);
        Assert.Null(harness.ViewModel.ErrorMessage);
    }

    [Fact]
    public async Task ChangeReadingViewModeAsync_WhenSwitchingToSinglePageLoadFails_KeepsContinuousState()
    {
        var loader = new MutableFailingPageImageLoader();
        var viewportController = new FixedViewportController(new ContinuousViewportPosition(1, 0));
        var harness = ReaderHarness.Create(pageCount: 2, pageImageLoader: loader);
        harness.ViewModel.SetViewportController(viewportController);

        await harness.ViewModel.OpenSourceAsync(harness.Source);
        await harness.ViewModel.ChangeReadingViewModeAsync(ReadingViewMode.ContinuousVertical);
        loader.FailPageIds.Add("page-1");

        await harness.ViewModel.ChangeReadingViewModeAsync(ReadingViewMode.SinglePage);

        Assert.True(harness.ViewModel.IsContinuousVertical);
        Assert.Equal(2, harness.ViewModel.ContinuousPages.Count);
        Assert.Equal(1, harness.ViewModel.CurrentPageNumber);
        Assert.Contains("No se pudo cambiar", harness.ViewModel.ErrorMessage);
    }

    [Fact]
    public async Task OpenSourceAsync_WhileInitialPageIsLoading_ShowsAndClearsLoadingState()
    {
        var loader = new BlockingPageImageLoader("page-0");
        var harness = ReaderHarness.Create(pageCount: 1, pageImageLoader: loader);

        var openTask = harness.ViewModel.OpenSourceAsync(harness.Source);
        await loader.WaitUntilBlockedAsync();

        Assert.True(harness.ViewModel.IsLoading);
        Assert.True(harness.ViewModel.IsLoadingIndeterminate);
        Assert.Contains("Cargando", harness.ViewModel.LoadingMessage);

        loader.Release();
        await openTask;

        Assert.False(harness.ViewModel.IsLoading);
        Assert.Equal(string.Empty, harness.ViewModel.LoadingMessage);
    }

    [Fact]
    public async Task GoNextAsync_WhilePageIsLoading_DoesNotShowTransitionLoadingState()
    {
        var loader = new BlockingPageImageLoader("page-1");
        var harness = ReaderHarness.Create(pageCount: 2, pageImageLoader: loader);
        await harness.ViewModel.OpenSourceAsync(harness.Source);

        var navigationTask = harness.ViewModel.GoNextAsync();
        await loader.WaitUntilBlockedAsync();

        Assert.False(harness.ViewModel.IsLoading);
        Assert.Equal(string.Empty, harness.ViewModel.LoadingMessage);

        loader.Release();
        await navigationTask;
    }

    [Fact]
    public async Task ChangeReadingViewModeAsync_WhenContinuousFails_ClearsLoadingState()
    {
        var harness = ReaderHarness.Create(pageCount: 3, failPageIds: new HashSet<string> { "page-1" });
        await harness.ViewModel.OpenSourceAsync(harness.Source);

        await harness.ViewModel.ChangeReadingViewModeAsync(ReadingViewMode.ContinuousVertical);

        Assert.False(harness.ViewModel.IsLoading);
        Assert.True(harness.ViewModel.IsSinglePage);
        Assert.Contains("No se pudo cambiar", harness.ViewModel.ErrorMessage);
    }

    [Fact]
    public async Task GoPreviousAsync_WhenNavigatingToPreviousPage_RestoresSinglePageScrollToBottom()
    {
        var viewportController = new FixedViewportController(new ContinuousViewportPosition(0, 0));
        var harness = ReaderHarness.Create(pageCount: 3);
        harness.ViewModel.SetViewportController(viewportController);

        await harness.ViewModel.OpenSourceAsync(harness.Source);
        await harness.ViewModel.GoNextAsync();
        viewportController.ResetCalls = 0;

        await harness.ViewModel.GoPreviousAsync();

        Assert.Equal(1, harness.ViewModel.CurrentPageNumber);
        Assert.Equal(1, viewportController.RestoreSinglePageBottomCalls);
        Assert.Equal(0, viewportController.ResetCalls);
        Assert.False(harness.ViewModel.IsLoading);
        Assert.Equal(string.Empty, harness.ViewModel.LoadingMessage);
    }

    [Fact]
    public async Task ChangeZoomByWheelAsync_ChangesZoomWithoutChangingFitMode()
    {
        var harness = ReaderHarness.Create(pageCount: 1);
        await harness.ViewModel.OpenSourceAsync(harness.Source);

        await harness.ViewModel.ChangeZoomByWheelAsync(1);

        Assert.Equal(PageFitMode.FitToScreen, harness.ViewModel.CurrentFitMode);
        Assert.Equal(110, harness.ViewModel.ZoomPercentage);
    }

    private sealed class ReaderHarness
    {
        private ReaderHarness(
            ReaderViewModel viewModel,
            ComicSource source,
            InMemoryReaderSettingsStore settingsStore)
        {
            ViewModel = viewModel;
            Source = source;
            SettingsStore = settingsStore;
        }

        public ReaderViewModel ViewModel { get; }

        public ComicSource Source { get; }

        public InMemoryReaderSettingsStore SettingsStore { get; }

        public static ReaderHarness Create(
            int pageCount,
            IReadOnlySet<string>? failPageIds = null,
            int continuousWindowRadius = 2,
            IPageImageLoader? pageImageLoader = null)
        {
            var source = new ComicSource(ComicSourceKind.Folder, "test-source");
            return Create(
                new Dictionary<string, ComicBook>
                {
                    [source.Location] = CreateComicBook("comic-1", "Test Comic", pageCount)
                },
                source,
                failPageIds,
                continuousWindowRadius,
                pageImageLoader);
        }

        public static ReaderHarness Create(
            IReadOnlyDictionary<string, ComicBook> comicsByLocation,
            ComicSource source,
            IReadOnlySet<string>? failPageIds = null,
            int continuousWindowRadius = 2,
            IPageImageLoader? pageImageLoader = null)
        {
            var progressStore = new InMemoryReadingProgressStore();
            var settingsStore = new InMemoryReaderSettingsStore();
            var viewModel = new ReaderViewModel(
                new NullFilePickerService(),
                new NullFullscreenService(),
                new NullApplicationExitService(),
                pageImageLoader ?? new StubPageImageLoader(failPageIds ?? new HashSet<string>()),
                new OpenComicUseCase(new StubComicSourceReader(comicsByLocation), progressStore),
                new NavigatePageUseCase(),
                new GetCurrentPageContentUseCase(new StubPageContentProvider()),
                new SaveReadingProgressUseCase(progressStore),
                new GetReadingProgressUseCase(progressStore),
                new GetReaderSettingsUseCase(settingsStore),
                new RecordOpenedComicUseCase(settingsStore),
                new SaveReaderPreferencesUseCase(settingsStore),
                continuousWindowRadius,
                initializeOnConstruction: false);

            return new ReaderHarness(viewModel, source, settingsStore);
        }

        public static ComicBook CreateComicBook(
            string id,
            string title,
            int pageCount,
            string pageIdPrefix = "page")
        {
            var pages = Enumerable
                .Range(0, pageCount)
                .Select(index => new ComicPage(
                    new PageId($"{pageIdPrefix}-{index}"),
                    new PageIndex(index),
                    $"Page {index + 1}"));

            return new ComicBook(new ComicBookId(id), title, pages);
        }
    }

    private sealed class StubComicSourceReader : IComicSourceReader
    {
        private readonly IReadOnlyDictionary<string, ComicBook> comicsByLocation;

        public StubComicSourceReader(IReadOnlyDictionary<string, ComicBook> comicsByLocation)
        {
            this.comicsByLocation = comicsByLocation;
        }

        public Task<ComicBook> OpenAsync(ComicSource source, CancellationToken cancellationToken)
        {
            return Task.FromResult(comicsByLocation[source.Location]);
        }
    }

    private sealed class StubPageContentProvider : IComicPageContentProvider
    {
        public Task<Stream> OpenPageAsync(
            ComicBookId comicBookId,
            PageId pageId,
            CancellationToken cancellationToken)
        {
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(pageId.Value));
            return Task.FromResult(stream);
        }
    }

    private sealed class StubPageImageLoader : IPageImageLoader
    {
        private readonly IReadOnlySet<string> failPageIds;

        public StubPageImageLoader(IReadOnlySet<string> failPageIds)
        {
            this.failPageIds = failPageIds;
        }

        public async Task<Bitmap> LoadAsync(Stream stream, CancellationToken cancellationToken)
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            var pageId = await reader.ReadToEndAsync(cancellationToken);
            if (failPageIds.Contains(pageId))
            {
                throw new InvalidOperationException($"Cannot load {pageId}.");
            }

            return (Bitmap)RuntimeHelpers.GetUninitializedObject(typeof(Bitmap));
        }
    }

    private sealed class MutableFailingPageImageLoader : IPageImageLoader
    {
        public HashSet<string> FailPageIds { get; } = new();

        public async Task<Bitmap> LoadAsync(Stream stream, CancellationToken cancellationToken)
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            var pageId = await reader.ReadToEndAsync(cancellationToken);
            if (FailPageIds.Contains(pageId))
            {
                throw new InvalidOperationException($"Cannot load {pageId}.");
            }

            return (Bitmap)RuntimeHelpers.GetUninitializedObject(typeof(Bitmap));
        }
    }

    private sealed class RecordingPageImageLoader : IPageImageLoader
    {
        public List<string> LoadedPageIds { get; } = new();

        public async Task<Bitmap> LoadAsync(Stream stream, CancellationToken cancellationToken)
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            var pageId = await reader.ReadToEndAsync(cancellationToken);
            LoadedPageIds.Add(pageId);
            return (Bitmap)RuntimeHelpers.GetUninitializedObject(typeof(Bitmap));
        }
    }

    private sealed class BlockingPageImageLoader : IPageImageLoader
    {
        private readonly string blockedPageId;
        private readonly TaskCompletionSource blocked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public BlockingPageImageLoader(string blockedPageId)
        {
            this.blockedPageId = blockedPageId;
        }

        public Task WaitUntilBlockedAsync() => blocked.Task;

        public void Release() => release.SetResult();

        public async Task<Bitmap> LoadAsync(Stream stream, CancellationToken cancellationToken)
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            var pageId = await reader.ReadToEndAsync(cancellationToken);
            if (pageId == blockedPageId)
            {
                blocked.SetResult();
                await release.Task;
            }

            return (Bitmap)RuntimeHelpers.GetUninitializedObject(typeof(Bitmap));
        }
    }

    private sealed class FixedViewportController : IReaderViewportController
    {
        private readonly ContinuousViewportPosition continuousViewportPosition;

        public FixedViewportController(ContinuousViewportPosition continuousViewportPosition)
        {
            this.continuousViewportPosition = continuousViewportPosition;
        }

        public bool CanScrollSinglePageUp => false;

        public bool CanScrollSinglePageDown => false;

        public double SinglePageViewportWidth { get; set; } = 980;

        public double SinglePageViewportHeight { get; set; } = 980;

        public double ContinuousViewportWidth { get; set; } = 980;

        public int ResetCalls { get; set; }

        public int RestoreSinglePageBottomCalls { get; private set; }

        public List<ContinuousViewportPosition> RestoredContinuousPositions { get; } = new();

        public void ResetSinglePageScroll()
        {
            ResetCalls++;
        }

        public void RestoreSinglePageScrollToBottom()
        {
            RestoreSinglePageBottomCalls++;
        }

        public void ScrollSinglePageBy(double deltaY)
        {
        }

        public ContinuousViewportPosition? CaptureContinuousViewportPosition()
        {
            return continuousViewportPosition;
        }

        public void RestoreContinuousViewportPosition(ContinuousViewportPosition position)
        {
            RestoredContinuousPositions.Add(position);
        }
    }

    private sealed class InMemoryReadingProgressStore : IReadingProgressStore
    {
        private readonly Dictionary<string, ReadingProgress> progressByComicId = new(StringComparer.OrdinalIgnoreCase);

        public Task<ReadingProgress?> GetAsync(ComicBookId comicBookId, CancellationToken cancellationToken)
        {
            progressByComicId.TryGetValue(comicBookId.Value, out var progress);
            return Task.FromResult(progress);
        }

        public Task SaveAsync(ReadingProgress progress, CancellationToken cancellationToken)
        {
            progressByComicId[progress.ComicBookId.Value] = progress;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryReaderSettingsStore : IReaderSettingsStore
    {
        private ReaderSettings settings = ReaderSettings.Default;
        private WindowPlacement? windowPlacement;

        public Task<ReaderSettings> GetAsync(CancellationToken cancellationToken) => Task.FromResult(settings);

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

    private sealed class NullFilePickerService : IFilePickerService
    {
        public Task<ComicSource?> PickFolderAsync(CancellationToken cancellationToken) => Task.FromResult<ComicSource?>(null);

        public Task<ComicSource?> PickCbzFileAsync(CancellationToken cancellationToken) => Task.FromResult<ComicSource?>(null);
    }

    private sealed class NullFullscreenService : IFullscreenService
    {
        public bool IsFullscreen => false;

        public void ToggleFullscreen()
        {
        }
    }

    private sealed class NullApplicationExitService : IApplicationExitService
    {
        public void Exit()
        {
        }
    }
}

