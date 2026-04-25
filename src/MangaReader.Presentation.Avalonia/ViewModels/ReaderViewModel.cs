using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Diagnostics;
using Avalonia.Media.Imaging;
using MangaReader.Application.Models;
using MangaReader.Application.UseCases;
using MangaReader.Application.UseCases.Settings;
using MangaReader.Domain.Entities;
using MangaReader.Domain.Enums;
using MangaReader.Domain.ValueObjects;
using MangaReader.Presentation.Avalonia.Commands;
using MangaReader.Presentation.Avalonia.Services;

namespace MangaReader.Presentation.Avalonia.ViewModels;

public sealed class ReaderViewModel : INotifyPropertyChanged
{
    private static readonly int[] DefaultZoomOptions = [80, 100, 125, 150, 200];
    private const double ContinuousDefaultDisplayWidth = 980;
    private const int ContinuousProgressSaveDelayMs = 500;
    private const int DefaultContinuousWindowRadius = 4;
    private const int MinimumZoomPercentage = 25;
    private const int MaximumZoomPercentage = 400;
    private const int WheelZoomStepPercentage = 10;
    private const int MinimumScrollSpeedPercentage = 25;
    private const int MaximumScrollSpeedPercentage = 300;
    private const double SinglePageKeyboardScrollBaseStep = 120;

    private readonly Guid instanceId = Guid.NewGuid();

    private readonly IFilePickerService filePickerService;
    private readonly IFullscreenService fullscreenService;
    private readonly IApplicationExitService applicationExitService;
    private readonly IPageImageLoader pageImageLoader;
    private readonly OpenComicUseCase openComicUseCase;
    private readonly NavigatePageUseCase navigatePageUseCase;
    private readonly GetCurrentPageContentUseCase getCurrentPageContentUseCase;
    private readonly SaveReadingProgressUseCase saveReadingProgressUseCase;
    private readonly GetReadingProgressUseCase getReadingProgressUseCase;
    private readonly GetReaderSettingsUseCase getReaderSettingsUseCase;
    private readonly RecordOpenedComicUseCase recordOpenedComicUseCase;
    private readonly SaveReaderPreferencesUseCase saveReaderPreferencesUseCase;
    private readonly ContinuousPageLoader continuousPageLoader;
    private readonly SemaphoreSlim loadOperationGate = new(1, 1);
    private readonly AsyncRelayCommand openFileCommand;
    private readonly AsyncRelayCommand openFolderCommand;
    private readonly AsyncRelayCommand nextPageCommand;
    private readonly AsyncRelayCommand previousPageCommand;
    private readonly RelayCommand toggleFullscreenCommand;
    private readonly RelayCommand exitCommand;
    private readonly AsyncRelayCommand goToPageCommand;
    private readonly AsyncRelayCommand fitToScreenCommand;
    private readonly AsyncRelayCommand fitToWidthCommand;
    private readonly AsyncRelayCommand actualSizeCommand;
    private readonly AsyncRelayCommand singlePageModeCommand;
    private readonly AsyncRelayCommand continuousVerticalModeCommand;
    private readonly AsyncRelayCommand zoom80Command;
    private readonly AsyncRelayCommand zoom100Command;
    private readonly AsyncRelayCommand zoom125Command;
    private readonly AsyncRelayCommand zoom150Command;
    private readonly AsyncRelayCommand zoom200Command;
    private readonly AsyncRelayCommand scrollSpeed50Command;
    private readonly AsyncRelayCommand scrollSpeed75Command;
    private readonly AsyncRelayCommand scrollSpeed100Command;
    private readonly AsyncRelayCommand scrollSpeed125Command;
    private readonly AsyncRelayCommand scrollSpeed150Command;
    private readonly AsyncRelayCommand scrollSpeed200Command;

    private ReadingSession? currentSession;
    private ReaderSettings currentSettings = ReaderSettings.Default;
    private ReadingProgress? restoredProgress;
    private IReaderViewportController? viewportController;
    private CancellationTokenSource? continuousProgressSaveDebounce;
    private CancellationTokenSource? continuousWindowLoadCancellation;
    private int? continuousWindowLoadCenterPageIndex;
    private CancellationTokenSource? activeLoadCancellation;
    private Bitmap? currentPageImage;
    private string comicTitle = "KomaRoute";
    private int currentPageNumber;
    private string pageNumberInput = string.Empty;
    private int totalPages;
    private bool canGoNext;
    private bool canGoPrevious;
    private bool isBusy;
    private string busyMessage = string.Empty;
    private string? errorMessage;
    private PageFitMode currentFitMode = PageFitMode.FitToScreen;
    private ReadingViewMode currentReadingViewMode = ReadingViewMode.SinglePage;
    private int zoomPercentage = ReaderSettings.DefaultZoomPercentage;
    private int scrollSpeedPercentage = ReaderSettings.DefaultScrollSpeedPercentage;
    private double currentZoomedImageWidth;
    private double currentZoomedImageHeight;
    private double continuousPageDisplayWidth = ContinuousDefaultDisplayWidth;
    private double lastContinuousViewportWidth;
    private bool isLoading;
    private string loadingMessage = string.Empty;
    private double loadingProgress;
    private bool isLoadingIndeterminate = true;

public ReaderViewModel(
        IFilePickerService filePickerService,
        IFullscreenService fullscreenService,
        IApplicationExitService applicationExitService,
        IPageImageLoader pageImageLoader,
        OpenComicUseCase openComicUseCase,
        NavigatePageUseCase navigatePageUseCase,
        GetCurrentPageContentUseCase getCurrentPageContentUseCase,
        SaveReadingProgressUseCase saveReadingProgressUseCase,
        GetReadingProgressUseCase getReadingProgressUseCase,
        GetReaderSettingsUseCase getReaderSettingsUseCase,
        RecordOpenedComicUseCase recordOpenedComicUseCase,
        SaveReaderPreferencesUseCase saveReaderPreferencesUseCase,
        int continuousWindowRadius = DefaultContinuousWindowRadius,
        bool initializeOnConstruction = true)
    {
        var t0 = Program.ElapsedMs;
        Console.WriteLine($"[{t0}ms] [ViewModel {instanceId}] Constructor START");

        this.filePickerService = filePickerService;
        this.fullscreenService = fullscreenService;
        this.applicationExitService = applicationExitService;
        this.pageImageLoader = pageImageLoader;
        this.openComicUseCase = openComicUseCase;
        this.navigatePageUseCase = navigatePageUseCase;
        this.getCurrentPageContentUseCase = getCurrentPageContentUseCase;
        this.saveReadingProgressUseCase = saveReadingProgressUseCase;
        this.getReadingProgressUseCase = getReadingProgressUseCase;
        this.getReaderSettingsUseCase = getReaderSettingsUseCase;
        this.recordOpenedComicUseCase = recordOpenedComicUseCase;
        this.saveReaderPreferencesUseCase = saveReaderPreferencesUseCase;
        continuousPageLoader = new ContinuousPageLoader(
            navigatePageUseCase,
            LoadPageImageAsync,
            continuousWindowRadius,
            ContinuousDefaultDisplayWidth);

        openFileCommand = new AsyncRelayCommand(OpenFileAsync, () => !IsBusy);
        openFolderCommand = new AsyncRelayCommand(OpenFolderAsync, () => !IsBusy);
        nextPageCommand = new AsyncRelayCommand(GoNextAsync, () => !IsBusy && CanGoNext && IsSinglePage);
        previousPageCommand = new AsyncRelayCommand(GoPreviousAsync, () => !IsBusy && CanGoPrevious && IsSinglePage);
        toggleFullscreenCommand = new RelayCommand(() => fullscreenService.ToggleFullscreen());
        exitCommand = new RelayCommand(() => this.applicationExitService.Exit());
        goToPageCommand = new AsyncRelayCommand(
            GoToPageInputAsync,
            () => !IsBusy && IsSinglePage && currentSession is not null);
        fitToScreenCommand = new AsyncRelayCommand(
            () => ChangeFitModeAsync(PageFitMode.FitToScreen),
            () => !IsBusy && CurrentFitMode != PageFitMode.FitToScreen);
        fitToWidthCommand = new AsyncRelayCommand(
            () => ChangeFitModeAsync(PageFitMode.FitToWidth),
            () => !IsBusy && CurrentFitMode != PageFitMode.FitToWidth);
        actualSizeCommand = new AsyncRelayCommand(
            () => ChangeFitModeAsync(PageFitMode.ActualSize),
            () => !IsBusy && CurrentFitMode != PageFitMode.ActualSize);
        singlePageModeCommand = new AsyncRelayCommand(
            () => ChangeReadingViewModeAsync(ReadingViewMode.SinglePage),
            () => !IsBusy && CurrentReadingViewMode != ReadingViewMode.SinglePage);
        continuousVerticalModeCommand = new AsyncRelayCommand(
            () => ChangeReadingViewModeAsync(ReadingViewMode.ContinuousVertical),
            () => !IsBusy && CurrentReadingViewMode != ReadingViewMode.ContinuousVertical && currentSession is not null);
        zoom80Command = new AsyncRelayCommand(() => ChangeZoomAsync(80), () => !IsBusy);
        zoom100Command = new AsyncRelayCommand(() => ChangeZoomAsync(100), () => !IsBusy);
        zoom125Command = new AsyncRelayCommand(() => ChangeZoomAsync(125), () => !IsBusy);
        zoom150Command = new AsyncRelayCommand(() => ChangeZoomAsync(150), () => !IsBusy);
        zoom200Command = new AsyncRelayCommand(() => ChangeZoomAsync(200), () => !IsBusy);
        scrollSpeed50Command = new AsyncRelayCommand(() => ChangeScrollSpeedAsync(50), () => !IsBusy);
        scrollSpeed75Command = new AsyncRelayCommand(() => ChangeScrollSpeedAsync(75), () => !IsBusy);
        scrollSpeed100Command = new AsyncRelayCommand(() => ChangeScrollSpeedAsync(100), () => !IsBusy);
        scrollSpeed125Command = new AsyncRelayCommand(() => ChangeScrollSpeedAsync(125), () => !IsBusy);
        scrollSpeed150Command = new AsyncRelayCommand(() => ChangeScrollSpeedAsync(150), () => !IsBusy);
        scrollSpeed200Command = new AsyncRelayCommand(() => ChangeScrollSpeedAsync(200), () => !IsBusy);

        var t1 = Program.ElapsedMs;
        Console.WriteLine($"[{t1}ms] [ViewModel {instanceId}] Constructor END, initializeOnConstruction={initializeOnConstruction}");

        if (initializeOnConstruction)
        {
            _ = InitializeAsync();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ICommand OpenFileCommand => openFileCommand;

    public ICommand OpenFolderCommand => openFolderCommand;

    public ICommand NextPageCommand => nextPageCommand;

    public ICommand PreviousPageCommand => previousPageCommand;

    public ICommand ToggleFullscreenCommand => toggleFullscreenCommand;

    public ICommand ExitCommand => exitCommand;

    public ICommand GoToPageCommand => goToPageCommand;

    public ICommand FitToScreenCommand => fitToScreenCommand;

    public ICommand FitToWidthCommand => fitToWidthCommand;

    public ICommand ActualSizeCommand => actualSizeCommand;

    public ICommand SinglePageModeCommand => singlePageModeCommand;

    public ICommand ContinuousVerticalModeCommand => continuousVerticalModeCommand;

    public ICommand Zoom80Command => zoom80Command;

    public ICommand Zoom100Command => zoom100Command;

    public ICommand Zoom125Command => zoom125Command;

    public ICommand Zoom150Command => zoom150Command;

    public ICommand Zoom200Command => zoom200Command;

    public ICommand ScrollSpeed50Command => scrollSpeed50Command;

    public ICommand ScrollSpeed75Command => scrollSpeed75Command;

    public ICommand ScrollSpeed100Command => scrollSpeed100Command;

    public ICommand ScrollSpeed125Command => scrollSpeed125Command;

    public ICommand ScrollSpeed150Command => scrollSpeed150Command;

    public ICommand ScrollSpeed200Command => scrollSpeed200Command;

    public IReadOnlyList<int> ZoomOptions => DefaultZoomOptions;

    public ObservableCollection<PageImageItem> ContinuousPages { get; } = new();

    public Bitmap? CurrentPageImage
    {
        get => currentPageImage;
        private set
        {
            if (ReferenceEquals(currentPageImage, value))
            {
                return;
            }

            SafeDisposeBitmap(currentPageImage);
            currentPageImage = value;
            RecalculateCurrentZoomedWidth();
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasPage));
            OnPropertyChanged(nameof(HasNoPage));
        }
    }

    public string ComicTitle
    {
        get => comicTitle;
        private set => SetProperty(ref comicTitle, value);
    }

    public int CurrentPageNumber
    {
        get => currentPageNumber;
        private set
        {
            if (SetProperty(ref currentPageNumber, value))
            {
                OnPropertyChanged(nameof(PageStatus));
                PageNumberInput = value > 0 ? value.ToString() : string.Empty;
            }
        }
    }

    public string PageNumberInput
    {
        get => pageNumberInput;
        set => SetProperty(ref pageNumberInput, value);
    }

    public int TotalPages
    {
        get => totalPages;
        private set
        {
            if (SetProperty(ref totalPages, value))
            {
                OnPropertyChanged(nameof(PageStatus));
            }
        }
    }

    public string PageStatus => TotalPages <= 0
        ? "0 / 0"
        : $"{CurrentPageNumber} / {TotalPages}";

    public bool CanGoNext
    {
        get => canGoNext;
        private set
        {
            if (SetProperty(ref canGoNext, value))
            {
                nextPageCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool CanGoPrevious
    {
        get => canGoPrevious;
        private set
        {
            if (SetProperty(ref canGoPrevious, value))
            {
                previousPageCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (SetProperty(ref isBusy, value))
            {
                RaiseCommandStates();
            }
        }
    }

    public string BusyMessage
    {
        get => busyMessage;
        private set => SetProperty(ref busyMessage, value);
    }

    public string? ErrorMessage
    {
        get => errorMessage;
        private set
        {
            if (SetProperty(ref errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasPage => CurrentPageImage is not null || ContinuousPages.Count > 0;

    public bool HasNoPage => CurrentPageImage is null && ContinuousPages.Count == 0 && !IsBusy;

    public PageFitMode CurrentFitMode
    {
        get => currentFitMode;
        private set
        {
            if (SetProperty(ref currentFitMode, value))
            {
                OnPropertyChanged(nameof(IsFitToScreen));
                OnPropertyChanged(nameof(IsFitToWidth));
                OnPropertyChanged(nameof(IsActualSize));
                OnPropertyChanged(nameof(IsCustomZoom));
                fitToScreenCommand.RaiseCanExecuteChanged();
                fitToWidthCommand.RaiseCanExecuteChanged();
                actualSizeCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public ReadingViewMode CurrentReadingViewMode
    {
        get => currentReadingViewMode;
        private set
        {
            if (SetProperty(ref currentReadingViewMode, value))
            {
                OnPropertyChanged(nameof(IsSinglePage));
                OnPropertyChanged(nameof(IsContinuousVertical));
                singlePageModeCommand.RaiseCanExecuteChanged();
                continuousVerticalModeCommand.RaiseCanExecuteChanged();
                nextPageCommand.RaiseCanExecuteChanged();
                previousPageCommand.RaiseCanExecuteChanged();
                goToPageCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public int ZoomPercentage
    {
        get => zoomPercentage;
        private set
        {
            if (SetProperty(ref zoomPercentage, value))
            {
                OnPropertyChanged(nameof(ZoomStatus));
                RecalculateCurrentZoomedWidth();
                if (IsContinuousVertical)
                {
                    RefreshContinuousViewportLayout();
                }
                else
                {
                    RecalculateContinuousPageWidths();
                }
            }
        }
    }

    public string ZoomStatus => $"{ZoomPercentage}%";

    public int ScrollSpeedPercentage
    {
        get => scrollSpeedPercentage;
        private set
        {
            if (SetProperty(ref scrollSpeedPercentage, value))
            {
                OnPropertyChanged(nameof(ScrollSpeedMultiplier));
                OnPropertyChanged(nameof(ScrollSpeedStatus));
            }
        }
    }

    public double ScrollSpeedMultiplier => ScrollSpeedPercentage / 100d;

    public string ScrollSpeedStatus => $"Velocidad {ScrollSpeedPercentage}%";

    public double CurrentZoomedImageWidth
    {
        get => currentZoomedImageWidth;
        private set => SetProperty(ref currentZoomedImageWidth, value);
    }

    public double CurrentZoomedImageHeight
    {
        get => currentZoomedImageHeight;
        private set => SetProperty(ref currentZoomedImageHeight, value);
    }

    public double ContinuousPageDisplayWidth
    {
        get => continuousPageDisplayWidth;
        private set => SetProperty(ref continuousPageDisplayWidth, value);
    }

    public bool IsFitToScreen => CurrentFitMode == PageFitMode.FitToScreen;

    public bool IsFitToWidth => CurrentFitMode == PageFitMode.FitToWidth;

    public bool IsActualSize => CurrentFitMode == PageFitMode.ActualSize;

    public bool IsCustomZoom => false;

    public bool IsSinglePage => CurrentReadingViewMode == ReadingViewMode.SinglePage;

    public bool IsContinuousVertical => CurrentReadingViewMode == ReadingViewMode.ContinuousVertical;

    public bool IsLoading
    {
        get => isLoading;
        private set
        {
            if (SetProperty(ref isLoading, value))
            {
                OnPropertyChanged(nameof(HasLoadingProgress));
                OnPropertyChanged(nameof(HasNoPage));
            }
        }
    }

    public string LoadingMessage
    {
        get => loadingMessage;
        private set => SetProperty(ref loadingMessage, value);
    }

    public double LoadingProgress
    {
        get => loadingProgress;
        private set => SetProperty(ref loadingProgress, Math.Clamp(value, 0, 100));
    }

    public bool IsLoadingIndeterminate
    {
        get => isLoadingIndeterminate;
        private set
        {
            if (SetProperty(ref isLoadingIndeterminate, value))
            {
                OnPropertyChanged(nameof(HasLoadingProgress));
            }
        }
    }

    public bool HasLoadingProgress => IsLoading && !IsLoadingIndeterminate;

    public void SetViewportController(IReaderViewportController controller)
    {
        viewportController = controller;
    }

    public async Task GoNextAsync()
    {
        if (currentSession is null || IsBusy || !IsSinglePage)
        {
            return;
        }

        await ApplyNavigationAsync(
            navigatePageUseCase.GoNext(currentSession),
            SinglePageScrollPlacement.Top);
    }

    public async Task GoPreviousAsync()
    {
        if (currentSession is null || IsBusy || !IsSinglePage)
        {
            return;
        }

        await ApplyNavigationAsync(
            navigatePageUseCase.GoPrevious(currentSession),
            SinglePageScrollPlacement.Bottom);
    }

    public async Task ScrollDownOrNextAsync()
    {
        if (!IsSinglePage || IsBusy)
        {
            return;
        }

        if (viewportController?.CanScrollSinglePageDown == true)
        {
            viewportController.ScrollSinglePageBy(GetSinglePageKeyboardScrollStep());
            return;
        }

        await GoNextAsync();
    }

    public async Task ScrollUpOrPreviousAsync()
    {
        if (!IsSinglePage || IsBusy)
        {
            return;
        }

        if (viewportController?.CanScrollSinglePageUp == true)
        {
            viewportController.ScrollSinglePageBy(-GetSinglePageKeyboardScrollStep());
            return;
        }

        await GoPreviousAsync();
    }

    public async Task GoToPageInputAsync()
    {
        if (currentSession is null || IsBusy || !IsSinglePage)
        {
            return;
        }

        if (!int.TryParse(PageNumberInput, out var requestedPageNumber))
        {
            ErrorMessage = "Introduce un número de página válido.";
            PageNumberInput = CurrentPageNumber.ToString();
            return;
        }

        if (requestedPageNumber < 1 || requestedPageNumber > TotalPages)
        {
            ErrorMessage = $"La página debe estar entre 1 y {TotalPages}.";
            PageNumberInput = CurrentPageNumber.ToString();
            return;
        }

        await ApplyNavigationAsync(
            navigatePageUseCase.GoTo(currentSession, requestedPageNumber - 1),
            SinglePageScrollPlacement.Top);
    }

    public void QueueSaveContinuousProgress()
    {
        if (!IsContinuousVertical || IsBusy || currentSession is null)
        {
            return;
        }

        QueueLoadContinuousWindowAroundViewport();

        continuousProgressSaveDebounce?.Cancel();
        continuousProgressSaveDebounce?.Dispose();
        continuousProgressSaveDebounce = new CancellationTokenSource();
        var cancellationToken = continuousProgressSaveDebounce.Token;

        _ = SaveContinuousProgressAfterDelayAsync(cancellationToken);
    }

    public void RefreshContinuousViewportLayout()
    {
        if (!IsContinuousVertical || currentSession is null || ContinuousPages.Count == 0)
        {
            return;
        }

        var anchor = viewportController?.CaptureContinuousViewportPosition();
        RecalculateContinuousPageWidths();

        if (anchor is not null)
        {
            viewportController?.RestoreContinuousViewportPosition(anchor.Value);
            QueueLoadContinuousWindowAroundPage(anchor.Value.ZeroBasedPageIndex);
            return;
        }

        QueueLoadContinuousWindowAroundViewport();
    }

    public void RefreshSinglePageViewportLayout()
    {
        RecalculateCurrentZoomedWidth();
    }

private async Task InitializeAsync()
    {
        var t0 = Program.ElapsedMs;
        Console.WriteLine($"[{t0}ms] [ViewModel {instanceId}] InitializeAsync START");

        try
        {
            currentSettings = await getReaderSettingsUseCase.ExecuteAsync(CancellationToken.None);
            ApplySettings(currentSettings);
            var t1 = Program.ElapsedMs;
            Console.WriteLine($"[{t1}ms] [ViewModel {instanceId}] InitializeAsync END");
        }
        catch (Exception exception)
        {
            var t1 = Program.ElapsedMs;
            Console.WriteLine($"[{t1}ms] [ViewModel {instanceId}] InitializeAsync ERROR: {exception.Message}");
            ErrorMessage = $"No se pudieron cargar las preferencias: {exception.Message}";
        }
    }

    private async Task OpenFileAsync()
    {
        try
        {
            var source = await filePickerService.PickCbzFileAsync(CancellationToken.None);
            if (source is not null)
            {
                await OpenSourceAsync(source);
            }
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo seleccionar el archivo: {exception.Message}";
        }
    }

    private async Task OpenFolderAsync()
    {
        try
        {
            var source = await filePickerService.PickFolderAsync(CancellationToken.None);
            if (source is not null)
            {
                await OpenSourceAsync(source);
            }
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo seleccionar la carpeta: {exception.Message}";
        }
    }

    public async Task OpenSourceAsync(ComicSource source)
    {
        var operation = await BeginLoadOperationAsync();
        var cancellationToken = operation.Token;
        var previousError = ErrorMessage;
        Bitmap? loadedPage = null;
        var pageCommitted = false;
        IReadOnlyList<PageImageItem>? continuousPages = null;
        var continuousPagesCommitted = false;

        try
        {
            ErrorMessage = null;
            IsBusy = true;
            BusyMessage = "Abriendo cómic...";
            StartLoading("Abriendo archivo...", indeterminate: true);

            var settings = await getReaderSettingsUseCase.ExecuteAsync(cancellationToken);
            UpdateLoading("Preparando archivo...", indeterminate: true);
            var openedSession = await Task.Run(
                async () => await openComicUseCase.ExecuteAsync(
                    source,
                    cancellationToken,
                    settings.ReadingDirection),
                cancellationToken);
            UpdateLoading("Cargando página inicial...", indeterminate: true);
            loadedPage = await LoadPageImageAsync(openedSession, cancellationToken);
            var progress = await getReadingProgressUseCase.ExecuteAsync(
                openedSession.ComicBook.Id,
                cancellationToken);

            var committedViewMode = settings.ReadingViewMode;

            if (settings.ReadingViewMode == ReadingViewMode.ContinuousVertical)
            {
                BusyMessage = "Cargando páginas...";
                StartLoading($"Preparando páginas 0 / {openedSession.ComicBook.PageCount.Value}", indeterminate: false);
                continuousPages = await LoadContinuousPagesAsync(openedSession, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            CancelContinuousProgressSave();
            CancelContinuousWindowLoad();
            ClearContinuousPages();
            currentSettings = settings;
            CurrentFitMode = NormalizeFitMode(settings.PageFitMode);
            CurrentReadingViewMode = committedViewMode;
            ZoomPercentage = settings.ZoomPercentage;
            currentSession = openedSession;
            restoredProgress = progress;
            ApplyState(ReadingState.FromSession(openedSession));
            CurrentPageImage = loadedPage;
            pageCommitted = true;

            if (continuousPages is not null)
            {
                ReplaceContinuousPages(continuousPages);
                continuousPagesCommitted = true;
                RestoreContinuousViewportFromProgress();
            }
            else
            {
                viewportController?.ResetSinglePageScroll();
            }

            await TryRecordOpenedComicAsync(source, openedSession.ComicBook.Title, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            if (!pageCommitted)
            {
                SafeDisposeBitmap(loadedPage);
                ErrorMessage = previousError;
            }

            if (!continuousPagesCommitted && continuousPages is not null)
            {
                DisposePageItems(continuousPages);
            }
        }
        catch (Exception exception)
        {
            if (!pageCommitted)
            {
                SafeDisposeBitmap(loadedPage);
            }

            if (!continuousPagesCommitted && continuousPages is not null)
            {
                DisposePageItems(continuousPages);
            }

            ErrorMessage = $"No se pudo abrir el cómic: {exception.Message}";
        }
        finally
        {
            BusyMessage = string.Empty;
            IsBusy = false;
            CompleteLoadOperation(operation);
            OnPropertyChanged(nameof(HasNoPage));
            StopLoading();
            RaiseCommandStates();
        }
    }

    private async Task ApplyNavigationAsync(
        NavigationResult navigationResult,
        SinglePageScrollPlacement scrollPlacement)
    {
        if (!navigationResult.PageChanged)
        {
            ApplyState(navigationResult.State);
            return;
        }

        var operation = await BeginLoadOperationAsync();
        var cancellationToken = operation.Token;
        Bitmap? loadedPage = null;
        var pageCommitted = false;

        try
        {
            ErrorMessage = null;
            IsBusy = true;
            BusyMessage = string.Empty;

            loadedPage = await LoadPageImageAsync(navigationResult.Session, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
            currentSession = navigationResult.Session;
            ApplyState(navigationResult.State);
            CurrentPageImage = loadedPage;
            pageCommitted = true;
            ApplySinglePageScrollPlacement(scrollPlacement);
            await TrySaveSinglePageProgressAsync(navigationResult.Session, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            if (!pageCommitted)
            {
                SafeDisposeBitmap(loadedPage);
            }
        }
        catch (Exception exception)
        {
            if (!pageCommitted)
            {
                SafeDisposeBitmap(loadedPage);
            }

            ErrorMessage = $"No se pudo cargar la página: {exception.Message}";
        }
        finally
        {
            BusyMessage = string.Empty;
            IsBusy = false;
            CompleteLoadOperation(operation);
        }
    }

    private async Task<Bitmap> LoadPageImageAsync(ReadingSession session, CancellationToken cancellationToken)
    {
        await using var stream = await Task.Run(
            async () => await getCurrentPageContentUseCase.ExecuteAsync(session, cancellationToken),
            cancellationToken);

        return await pageImageLoader.LoadAsync(stream, cancellationToken);
    }

    private async Task<IReadOnlyList<PageImageItem>> LoadContinuousPagesAsync(
        ReadingSession sourceSession,
        CancellationToken cancellationToken)
    {
        return await continuousPageLoader.CreateWindowAsync(
            sourceSession,
            sourceSession.CurrentPageIndex.Value,
            CurrentFitMode,
            ZoomPercentage,
            GetContinuousViewportWidth(),
            (message, indeterminate, progress) => UpdateLoading(message, indeterminate, progress),
            cancellationToken);
    }
    private async Task ChangeFitModeAsync(PageFitMode pageFitMode)
    {
        try
        {
            CurrentFitMode = pageFitMode;
            if (IsContinuousVertical)
            {
                RefreshContinuousViewportLayout();
            }
            else
            {
                RecalculateCurrentZoomedWidth();
                RecalculateContinuousPageWidths();
            }

            await SaveCurrentPreferencesAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo guardar la preferencia de visualización: {exception.Message}";
        }
    }

    public async Task ChangeReadingViewModeAsync(ReadingViewMode readingViewMode)
    {
        if (CurrentReadingViewMode == readingViewMode)
        {
            return;
        }

        var operation = await BeginLoadOperationAsync();
        var cancellationToken = operation.Token;
        var previousMode = CurrentReadingViewMode;
        var committed = false;

        try
        {
            ErrorMessage = null;
            IsBusy = true;
            BusyMessage = readingViewMode == ReadingViewMode.ContinuousVertical
                ? "Preparando lectura continua..."
                : "Preparando página...";
            StartLoading(
                readingViewMode == ReadingViewMode.ContinuousVertical
                    ? "Preparando lectura continua..."
                : "Preparando página...",
                indeterminate: readingViewMode != ReadingViewMode.ContinuousVertical);

            if (currentSession is null)
            {
                return;
            }

            if (readingViewMode == ReadingViewMode.ContinuousVertical)
            {
                await CommitContinuousModeAsync(cancellationToken);
            }
            else
            {
                await CommitSinglePageModeAsync(cancellationToken);
            }

            committed = true;
            await TrySaveCurrentPreferencesAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            if (!committed)
            {
                CurrentReadingViewMode = previousMode;
            }
        }
        catch (Exception exception)
        {
            if (!committed)
            {
                CurrentReadingViewMode = previousMode;
            }

            ErrorMessage = $"No se pudo cambiar el modo de lectura: {exception.Message}";
        }
        finally
        {
            BusyMessage = string.Empty;
            IsBusy = false;
            CompleteLoadOperation(operation);
            StopLoading();
            RaiseCommandStates();
        }
    }

    private async Task CommitContinuousModeAsync(CancellationToken cancellationToken)
    {
        if (currentSession is null)
        {
            return;
        }

        BusyMessage = "Cargando páginas...";
        StartLoading($"Preparando páginas 0 / {currentSession.ComicBook.PageCount.Value}", indeterminate: false);
        IReadOnlyList<PageImageItem>? continuousPages = null;
        var committed = false;

        try
        {
            continuousPages = await LoadContinuousPagesAsync(currentSession, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            CancelContinuousProgressSave();
            CancelContinuousWindowLoad();
            ReplaceContinuousPages(continuousPages);
            committed = true;
            CurrentReadingViewMode = ReadingViewMode.ContinuousVertical;
            RestoreContinuousViewportAtCurrentPage();
        }
        finally
        {
            if (!committed && continuousPages is not null)
            {
                DisposePageItems(continuousPages);
            }
        }
    }

    private async Task CommitSinglePageModeAsync(CancellationToken cancellationToken)
    {
        if (currentSession is null)
        {
            return;
        }

        var targetSession = currentSession;
        ContinuousReadingPosition? continuousPosition = null;
        var viewportPosition = viewportController?.CaptureContinuousViewportPosition();
        CancelContinuousWindowLoad();
        if (viewportPosition is not null)
        {
            var pageIndex = new PageIndex(viewportPosition.Value.ZeroBasedPageIndex);
            if (pageIndex.IsWithin(currentSession.ComicBook.PageCount))
            {
                targetSession = currentSession.GoTo(pageIndex);
                continuousPosition = new ContinuousReadingPosition(
                    pageIndex,
                    viewportPosition.Value.RelativeOffset);
            }
        }

        Bitmap? loadedPage = null;
        var committed = false;

        try
        {
            loadedPage = await LoadPageImageAsync(targetSession, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            CancelContinuousProgressSave();
            ClearContinuousPages();
            currentSession = targetSession;
            ApplyState(ReadingState.FromSession(targetSession));
            CurrentReadingViewMode = ReadingViewMode.SinglePage;
            CurrentPageImage = loadedPage;
            committed = true;
            viewportController?.ResetSinglePageScroll();

            if (continuousPosition is not null)
            {
                await TrySaveContinuousPositionProgressAsync(targetSession, continuousPosition.Value, cancellationToken);
            }
            else
            {
                await TrySaveSinglePageProgressAsync(targetSession, cancellationToken);
            }
        }
        finally
        {
            if (!committed)
            {
                SafeDisposeBitmap(loadedPage);
            }
        }
    }
    private async Task ChangeZoomAsync(int percentage)
    {
        try
        {
            ZoomPercentage = NormalizeZoomPercentage(percentage);
            await SaveCurrentPreferencesAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo guardar el zoom: {exception.Message}";
        }
    }

    private async Task SaveCurrentPreferencesAsync(CancellationToken cancellationToken)
    {
        var readingDirection = currentSession?.ReadingDirection ?? currentSettings.ReadingDirection;
        await saveReaderPreferencesUseCase.ExecuteAsync(
            CurrentFitMode,
            readingDirection,
            CurrentReadingViewMode,
            ZoomPercentage,
            ScrollSpeedPercentage,
            cancellationToken);
        currentSettings = await getReaderSettingsUseCase.ExecuteAsync(cancellationToken);
    }

    private async Task TrySaveCurrentPreferencesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SaveCurrentPreferencesAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo guardar la preferencia de lectura: {exception.Message}";
        }
    }

    private async Task TrySaveSinglePageProgressAsync(
        ReadingSession session,
        CancellationToken cancellationToken)
    {
        try
        {
            await saveReadingProgressUseCase.ExecuteAsync(session, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo guardar el progreso: {exception.Message}";
        }
    }

    private async Task TrySaveContinuousPositionProgressAsync(
        ReadingSession session,
        ContinuousReadingPosition continuousPosition,
        CancellationToken cancellationToken)
    {
        try
        {
            await saveReadingProgressUseCase.ExecuteAsync(
                session,
                continuousPosition,
                cancellationToken);
            restoredProgress = new ReadingProgress(
                session.ComicBook.Id,
                continuousPosition.PageIndex,
                DateTimeOffset.UtcNow,
                continuousPosition);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo guardar el progreso: {exception.Message}";
        }
    }

    private async Task TryRecordOpenedComicAsync(
        ComicSource source,
        string title,
        CancellationToken cancellationToken)
    {
        try
        {
            await recordOpenedComicUseCase.ExecuteAsync(source, title, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo actualizar recientes: {exception.Message}";
        }
    }

    private void ApplySettings(ReaderSettings settings)
    {
        CurrentFitMode = NormalizeFitMode(settings.PageFitMode);
        CurrentReadingViewMode = settings.ReadingViewMode;
        ZoomPercentage = settings.ZoomPercentage;
        ScrollSpeedPercentage = NormalizeScrollSpeedPercentage(settings.ScrollSpeedPercentage);
    }

    private static PageFitMode NormalizeFitMode(PageFitMode pageFitMode)
    {
        return pageFitMode switch
        {
            PageFitMode.FitToWidth => PageFitMode.FitToWidth,
            PageFitMode.ActualSize => PageFitMode.ActualSize,
            _ => PageFitMode.FitToScreen
        };
    }

    private void ApplySinglePageScrollPlacement(SinglePageScrollPlacement placement)
    {
        if (placement == SinglePageScrollPlacement.Bottom)
        {
            viewportController?.RestoreSinglePageScrollToBottom();
            return;
        }

        viewportController?.ResetSinglePageScroll();
    }

    private void ApplyState(ReadingState state)
    {
        ComicTitle = state.ComicTitle;
        CurrentPageNumber = state.CurrentPageNumber;
        TotalPages = state.TotalPages;
        CanGoNext = state.CanGoNext;
        CanGoPrevious = state.CanGoPrevious;
    }

    private void RecalculateCurrentZoomedWidth()
    {
        if (CurrentPageImage is null)
        {
            CurrentZoomedImageWidth = 0;
            CurrentZoomedImageHeight = 0;
            return;
        }

        CurrentZoomedImageWidth = CalculateDisplayWidth(CurrentPageImage);
        CurrentZoomedImageHeight = CalculateDisplayHeight(CurrentPageImage);
    }

    private void RecalculateContinuousPageWidths()
    {
        ContinuousPageDisplayWidth = continuousPageLoader.CalculateContinuousDisplayWidth(
            CurrentFitMode,
            ZoomPercentage,
            GetContinuousViewportWidth());
        continuousPageLoader.RecalculatePageSizes(
            ContinuousPages,
            CurrentFitMode,
            ZoomPercentage,
            GetContinuousViewportWidth());
    }

    private double CalculateDisplayWidth(Bitmap image)
    {
        return CalculateDisplaySize(image).Width;
    }

    private double CalculateDisplayHeight(Bitmap image)
    {
        return CalculateDisplaySize(image).Height;
    }

    private (double Width, double Height) CalculateDisplaySize(Bitmap image)
    {
        var pixelSize = GetPixelSizeOrDefault(image);
        if (pixelSize.Width <= 0)
        {
            return (0, 0);
        }

        var baseScale = CurrentFitMode switch
        {
            PageFitMode.FitToScreen => CalculateFitToScreenScale(pixelSize),
            PageFitMode.FitToWidth => GetSinglePageViewportWidth() / pixelSize.Width,
            PageFitMode.ActualSize => 1d,
            _ => CalculateFitToScreenScale(pixelSize)
        };

        var finalScale = Math.Max(0.01, baseScale) * ZoomPercentage / 100d;
        return (pixelSize.Width * finalScale, pixelSize.Height * finalScale);
    }

    private double CalculateFitToScreenScale(global::Avalonia.PixelSize pixelSize)
    {
        var viewportWidth = GetSinglePageViewportWidth();
        var viewportHeight = GetSinglePageViewportHeight();

        if (viewportWidth <= 0 || viewportHeight <= 0 || pixelSize.Width <= 0 || pixelSize.Height <= 0)
        {
            return 1d;
        }

        return Math.Min(viewportWidth / pixelSize.Width, viewportHeight / pixelSize.Height);
    }

    private static global::Avalonia.PixelSize GetPixelSizeOrDefault(Bitmap image)
    {
        try
        {
            return image.PixelSize;
        }
        catch (NullReferenceException)
        {
            // Tests use uninitialized Avalonia Bitmap instances to verify ViewModel invariants without platform decoding.
            return new global::Avalonia.PixelSize(1, 1);
        }
    }

    private void StartLoading(string message, bool indeterminate, double progress = 0)
    {
        LoadingMessage = message;
        IsLoadingIndeterminate = indeterminate;
        LoadingProgress = progress;
        IsLoading = true;
    }

    private void UpdateLoading(string message, bool indeterminate, double? progress = null)
    {
        LoadingMessage = message;
        IsLoadingIndeterminate = indeterminate;
        if (progress is not null)
        {
            LoadingProgress = progress.Value;
        }
    }

    private void StopLoading()
    {
        IsLoading = false;
        LoadingMessage = string.Empty;
        LoadingProgress = 0;
        IsLoadingIndeterminate = true;
    }

    private async Task SaveContinuousProgressAfterDelayAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(ContinuousProgressSaveDelayMs, cancellationToken);
            await SaveContinuousProgressAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo guardar el progreso continuo: {exception.Message}";
        }
    }

    public async Task ChangeZoomByWheelAsync(double wheelDelta)
    {
        var direction = wheelDelta > 0 ? 1 : -1;
        await ChangeZoomAsync(ZoomPercentage + direction * WheelZoomStepPercentage);
    }

    private async Task ChangeScrollSpeedAsync(int percentage)
    {
        try
        {
            ScrollSpeedPercentage = NormalizeScrollSpeedPercentage(percentage);
            await SaveCurrentPreferencesAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo guardar la velocidad de desplazamiento: {exception.Message}";
        }
    }

    private void QueueLoadContinuousWindowAroundViewport()
    {
        var viewportPosition = viewportController?.CaptureContinuousViewportPosition();
        if (viewportPosition is null || currentSession is null || ContinuousPages.Count == 0)
        {
            return;
        }

        var pageIndex = new PageIndex(viewportPosition.Value.ZeroBasedPageIndex);
        if (!pageIndex.IsWithin(currentSession.ComicBook.PageCount))
        {
            return;
        }

        QueueLoadContinuousWindowAroundPage(pageIndex.Value);
    }

    private void QueueLoadContinuousWindowAroundPage(int zeroBasedPageIndex)
    {
        if (continuousPageLoader.IsWindowLoaded(ContinuousPages, zeroBasedPageIndex))
        {
            return;
        }

        if (continuousWindowLoadCenterPageIndex == zeroBasedPageIndex
            && continuousWindowLoadCancellation is not null
            && !continuousWindowLoadCancellation.IsCancellationRequested)
        {
            return;
        }

        CancelContinuousWindowLoad();
        continuousWindowLoadCancellation = new CancellationTokenSource();
        continuousWindowLoadCenterPageIndex = zeroBasedPageIndex;
        var cancellationToken = continuousWindowLoadCancellation.Token;
        _ = LoadContinuousWindowAroundPageAsync(zeroBasedPageIndex, cancellationToken);
    }

    private async Task LoadContinuousWindowAroundPageAsync(int zeroBasedPageIndex, CancellationToken cancellationToken)
    {
        if (currentSession is null)
        {
            return;
        }

        try
        {
            await continuousPageLoader.LoadWindowAsync(
                currentSession,
                ContinuousPages,
                zeroBasedPageIndex,
                CurrentFitMode,
                ZoomPercentage,
                GetContinuousViewportWidth(),
                updateLoading: null,
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            ErrorMessage = $"No se pudo cargar la ventana continua: {exception.Message}";
        }
        finally
        {
            if (continuousWindowLoadCenterPageIndex == zeroBasedPageIndex)
            {
                continuousWindowLoadCenterPageIndex = null;
            }
        }
    }

    private double GetContinuousViewportWidth()
    {
        var viewportWidth = viewportController?.ContinuousViewportWidth ?? 0;
        if (viewportWidth > 0)
        {
            lastContinuousViewportWidth = viewportWidth;
            return viewportWidth;
        }

        return lastContinuousViewportWidth > 0
            ? lastContinuousViewportWidth
            : ContinuousDefaultDisplayWidth;
    }

    private double GetSinglePageViewportWidth()
    {
        return viewportController?.SinglePageViewportWidth > 0
            ? viewportController.SinglePageViewportWidth
            : ContinuousDefaultDisplayWidth;
    }

    private double GetSinglePageViewportHeight()
    {
        return viewportController?.SinglePageViewportHeight > 0
            ? viewportController.SinglePageViewportHeight
            : ContinuousDefaultDisplayWidth;
    }

    private static int NormalizeZoomPercentage(int percentage)
    {
        return Math.Clamp(percentage, MinimumZoomPercentage, MaximumZoomPercentage);
    }

    private static int NormalizeScrollSpeedPercentage(int percentage)
    {
        return Math.Clamp(percentage, MinimumScrollSpeedPercentage, MaximumScrollSpeedPercentage);
    }

    private double GetSinglePageKeyboardScrollStep()
    {
        return SinglePageKeyboardScrollBaseStep * ScrollSpeedMultiplier;
    }

    private async Task SaveContinuousProgressAsync(CancellationToken cancellationToken)
    {
        if (currentSession is null)
        {
            return;
        }

        var viewportPosition = viewportController?.CaptureContinuousViewportPosition();
        if (viewportPosition is null)
        {
            return;
        }

        var pageIndex = new PageIndex(viewportPosition.Value.ZeroBasedPageIndex);
        if (!pageIndex.IsWithin(currentSession.ComicBook.PageCount))
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        currentSession = currentSession.GoTo(pageIndex);
        ApplyState(ReadingState.FromSession(currentSession));

        var continuousPosition = new ContinuousReadingPosition(
            pageIndex,
            viewportPosition.Value.RelativeOffset);

        await saveReadingProgressUseCase.ExecuteAsync(
            currentSession,
            continuousPosition,
            cancellationToken);
        restoredProgress = new ReadingProgress(
            currentSession.ComicBook.Id,
            pageIndex,
            DateTimeOffset.UtcNow,
            continuousPosition);
    }

    private async Task SyncSinglePageWithContinuousViewportAsync(CancellationToken cancellationToken)
    {
        if (currentSession is null)
        {
            return;
        }

        var viewportPosition = viewportController?.CaptureContinuousViewportPosition();
        if (viewportPosition is null)
        {
            return;
        }

        var pageIndex = new PageIndex(viewportPosition.Value.ZeroBasedPageIndex);
        if (!pageIndex.IsWithin(currentSession.ComicBook.PageCount))
        {
            return;
        }

        currentSession = currentSession.GoTo(pageIndex);
        ApplyState(ReadingState.FromSession(currentSession));
        await saveReadingProgressUseCase.ExecuteAsync(
            currentSession,
            new ContinuousReadingPosition(pageIndex, viewportPosition.Value.RelativeOffset),
            cancellationToken);
    }

    private void RestoreContinuousViewportFromProgress()
    {
        var continuousPosition = restoredProgress?.ContinuousPosition;
        if (continuousPosition is not null)
        {
            viewportController?.RestoreContinuousViewportPosition(
                new ContinuousViewportPosition(
                    continuousPosition.Value.PageIndex.Value,
                    continuousPosition.Value.RelativeOffset));
            return;
        }

        RestoreContinuousViewportAtCurrentPage();
    }

    private void RestoreContinuousViewportAtCurrentPage()
    {
        if (currentSession is null)
        {
            return;
        }

        viewportController?.RestoreContinuousViewportPosition(
            new ContinuousViewportPosition(
                currentSession.CurrentPageIndex.Value,
                0));
    }

    private void ClearContinuousPages()
    {
        foreach (var page in ContinuousPages)
        {
            page.Dispose();
        }

        ContinuousPages.Clear();
        OnPropertyChanged(nameof(HasPage));
        OnPropertyChanged(nameof(HasNoPage));
    }

    public void ReportUnexpectedUiException(Exception exception)
    {
        ErrorMessage = $"Error inesperado en la interfaz: {exception.Message}";
    }

    private async Task<LoadOperation> BeginLoadOperationAsync()
    {
        var operation = new LoadOperation(new CancellationTokenSource());
        var previousOperationCancellation = Interlocked.Exchange(
            ref activeLoadCancellation,
            operation.Cancellation);
        CancelLoadOperation(previousOperationCancellation);

        try
        {
            await loadOperationGate.WaitAsync(operation.Token);
            operation.MarkGateAcquired();
            operation.Token.ThrowIfCancellationRequested();
            return operation;
        }
        catch
        {
            CompleteLoadOperation(operation);
            throw;
        }
    }

    private void CompleteLoadOperation(LoadOperation operation)
    {
        if (ReferenceEquals(activeLoadCancellation, operation.Cancellation))
        {
            activeLoadCancellation = null;
        }

        operation.Dispose(loadOperationGate);
    }

    private static void CancelLoadOperation(CancellationTokenSource? cancellation)
    {
        if (cancellation is null)
        {
            return;
        }

        try
        {
            cancellation.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private void CancelContinuousProgressSave()
    {
        continuousProgressSaveDebounce?.Cancel();
        continuousProgressSaveDebounce?.Dispose();
        continuousProgressSaveDebounce = null;
    }

    private void CancelContinuousWindowLoad()
    {
        continuousWindowLoadCancellation?.Cancel();
        continuousWindowLoadCancellation?.Dispose();
        continuousWindowLoadCancellation = null;
        continuousWindowLoadCenterPageIndex = null;
    }

    private void ReplaceContinuousPages(IReadOnlyList<PageImageItem> pages)
    {
        ClearContinuousPages();

        foreach (var page in pages)
        {
            ContinuousPages.Add(page);
        }

        OnPropertyChanged(nameof(HasPage));
        OnPropertyChanged(nameof(HasNoPage));
    }

    private static void DisposePageItems(IEnumerable<PageImageItem> pages)
    {
        foreach (var page in pages)
        {
            page.Dispose();
        }
    }

    internal static void SafeDisposeBitmap(Bitmap? bitmap)
    {
        if (bitmap is null)
        {
            return;
        }

        try
        {
            bitmap.Dispose();
        }
        catch (NullReferenceException)
        {
            // Tests use uninitialized Avalonia Bitmap instances to avoid platform decoding.
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private void RaiseCommandStates()
    {
        openFileCommand.RaiseCanExecuteChanged();
        openFolderCommand.RaiseCanExecuteChanged();
        nextPageCommand.RaiseCanExecuteChanged();
        previousPageCommand.RaiseCanExecuteChanged();
        goToPageCommand.RaiseCanExecuteChanged();
        fitToScreenCommand.RaiseCanExecuteChanged();
        fitToWidthCommand.RaiseCanExecuteChanged();
        actualSizeCommand.RaiseCanExecuteChanged();
        singlePageModeCommand.RaiseCanExecuteChanged();
        continuousVerticalModeCommand.RaiseCanExecuteChanged();
        zoom80Command.RaiseCanExecuteChanged();
        zoom100Command.RaiseCanExecuteChanged();
        zoom125Command.RaiseCanExecuteChanged();
        zoom150Command.RaiseCanExecuteChanged();
        zoom200Command.RaiseCanExecuteChanged();
        scrollSpeed50Command.RaiseCanExecuteChanged();
        scrollSpeed75Command.RaiseCanExecuteChanged();
        scrollSpeed100Command.RaiseCanExecuteChanged();
        scrollSpeed125Command.RaiseCanExecuteChanged();
        scrollSpeed150Command.RaiseCanExecuteChanged();
        scrollSpeed200Command.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(HasNoPage));
    }

    private bool SetProperty<T>(
        ref T backingField,
        T value,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(backingField, value))
        {
            return false;
        }

        backingField = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private sealed class LoadOperation
    {
        private bool gateAcquired;
        private bool disposed;

        public LoadOperation(CancellationTokenSource cancellation)
        {
            Cancellation = cancellation;
        }

        public CancellationTokenSource Cancellation { get; }

        public CancellationToken Token => Cancellation.Token;

        public void MarkGateAcquired()
        {
            gateAcquired = true;
        }

        public void Dispose(SemaphoreSlim gate)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            if (gateAcquired)
            {
                gate.Release();
            }

            Cancellation.Dispose();
        }
    }

    private enum SinglePageScrollPlacement
    {
        Top,
        Bottom
    }
}





