using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using MangaReader.Presentation.Avalonia.Services;
using MangaReader.Presentation.Avalonia.ViewModels;

namespace MangaReader.Presentation.Avalonia.Views;

public sealed partial class ReaderView : UserControl, IReaderViewportController
{
    private const double WheelScrollStep = 120;
    private const double KeyboardScrollStep = 120;
    private const double KeyboardPageScrollRatio = 0.85;
    private const double EdgeTolerance = 1;
    private const double ContinuousPageSpacing = 10;

    private ScrollViewer? singlePageScrollViewer;
    private ScrollViewer? continuousScrollViewer;
    private int continuousViewportRefreshVersion;

    public ReaderView()
    {
        InitializeComponent();

        Focusable = true;
        DataContextChanged += OnDataContextChanged;
        AttachedToVisualTree += OnAttachedToVisualTree;
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        AddHandler(PointerWheelChangedEvent, OnPointerWheelChanged, RoutingStrategies.Tunnel);
    }

    public bool CanScrollSinglePageUp
    {
        get
        {
            var scrollViewer = GetActiveSinglePageScrollViewer();
            return scrollViewer is not null && scrollViewer.Offset.Y > EdgeTolerance;
        }
    }

    public bool CanScrollSinglePageDown
    {
        get
        {
            var scrollViewer = GetActiveSinglePageScrollViewer();
            if (scrollViewer is null)
            {
                return false;
            }

            return scrollViewer.Offset.Y < GetMaxVerticalOffset(scrollViewer) - EdgeTolerance;
        }
    }

    public double ContinuousViewportWidth => continuousScrollViewer?.Viewport.Width > 0
        ? continuousScrollViewer.Viewport.Width
        : continuousScrollViewer?.Bounds.Width ?? 0;

    public double SinglePageViewportWidth => singlePageScrollViewer?.Viewport.Width > 0
        ? singlePageScrollViewer.Viewport.Width
        : singlePageScrollViewer?.Bounds.Width ?? 0;

    public double SinglePageViewportHeight => singlePageScrollViewer?.Viewport.Height > 0
        ? singlePageScrollViewer.Viewport.Height
        : singlePageScrollViewer?.Bounds.Height ?? 0;

    public void ResetSinglePageScroll()
    {
        ResetScrollViewer(singlePageScrollViewer);
    }

    public void RestoreSinglePageScrollToBottom()
    {
        var scrollViewer = GetActiveSinglePageScrollViewer();
        if (scrollViewer is null)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            var maxOffset = GetMaxVerticalOffset(scrollViewer);
            scrollViewer.Offset = new Vector(scrollViewer.Offset.X, maxOffset);
        });
    }

    public void ScrollSinglePageBy(double deltaY)
    {
        var scrollViewer = GetActiveSinglePageScrollViewer();
        if (scrollViewer is null)
        {
            return;
        }

        var maxOffset = GetMaxVerticalOffset(scrollViewer);
        var nextY = Math.Clamp(scrollViewer.Offset.Y + deltaY, 0, maxOffset);
        scrollViewer.Offset = new Vector(scrollViewer.Offset.X, nextY);
    }

    public ContinuousViewportPosition? CaptureContinuousViewportPosition()
    {
        if (DataContext is not ReaderViewModel viewModel
            || continuousScrollViewer is null
            || viewModel.ContinuousPages.Count == 0)
        {
            return null;
        }

        var viewportCenterY = continuousScrollViewer.Offset.Y + continuousScrollViewer.Viewport.Height / 2;
        var currentTop = 0d;

        for (var index = 0; index < viewModel.ContinuousPages.Count; index++)
        {
            var page = viewModel.ContinuousPages[index];
            var pageHeight = Math.Max(page.DisplayHeight, 1);
            var pageBottom = currentTop + pageHeight;

            if (viewportCenterY <= pageBottom || index == viewModel.ContinuousPages.Count - 1)
            {
                var relativeOffset = Math.Clamp((viewportCenterY - currentTop) / pageHeight, 0, 1);
                return new ContinuousViewportPosition(index, relativeOffset);
            }

            currentTop = pageBottom + ContinuousPageSpacing;
        }

        return null;
    }

    public void RestoreContinuousViewportPosition(ContinuousViewportPosition position)
    {
        if (continuousScrollViewer is null)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (DataContext is not ReaderViewModel viewModel || viewModel.ContinuousPages.Count == 0)
            {
                return;
            }

            var targetIndex = Math.Clamp(position.ZeroBasedPageIndex, 0, viewModel.ContinuousPages.Count - 1);
            var targetTop = 0d;

            for (var index = 0; index < targetIndex; index++)
            {
                targetTop += Math.Max(viewModel.ContinuousPages[index].DisplayHeight, 1) + ContinuousPageSpacing;
            }

            var targetPageHeight = Math.Max(viewModel.ContinuousPages[targetIndex].DisplayHeight, 1);
            var targetY = targetTop
                + targetPageHeight * Math.Clamp(position.RelativeOffset, 0, 1)
                - continuousScrollViewer.Viewport.Height / 2;
            var maxOffset = GetMaxVerticalOffset(continuousScrollViewer);
            continuousScrollViewer.Offset = new Vector(
                continuousScrollViewer.Offset.X,
                Math.Clamp(targetY, 0, maxOffset));
        });
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
        singlePageScrollViewer = this.FindControl<ScrollViewer>("SinglePageScrollViewer");
        continuousScrollViewer = this.FindControl<ScrollViewer>("ContinuousScrollViewer");

        if (singlePageScrollViewer is not null)
        {
            singlePageScrollViewer.PropertyChanged += OnSinglePageScrollViewerPropertyChanged;
        }

        if (continuousScrollViewer is not null)
        {
            continuousScrollViewer.PropertyChanged += OnContinuousScrollViewerPropertyChanged;
        }
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is ReaderViewModel viewModel)
        {
            viewModel.SetViewportController(this);
        }
    }

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        Focus();
    }

    private async void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not ReaderViewModel viewModel)
        {
            return;
        }

        try
        {
            if (viewModel.IsContinuousVertical)
            {
                e.Handled = HandleContinuousKey(e, viewModel);
                return;
            }

            switch (e.Key)
            {
                case Key.Space:
                case Key.Down:
                    e.Handled = true;
                    await viewModel.ScrollDownOrNextAsync();
                    break;
                case Key.Up:
                    e.Handled = true;
                    await viewModel.ScrollUpOrPreviousAsync();
                    break;
                case Key.Right:
                    e.Handled = true;
                    if (!e.KeyModifiers.HasFlag(KeyModifiers.Shift) && TryScrollSinglePageHorizontal(GetKeyboardScrollStep(viewModel)))
                    {
                        return;
                    }

                    await viewModel.GoNextAsync();
                    break;
                case Key.Left:
                    e.Handled = true;
                    if (!e.KeyModifiers.HasFlag(KeyModifiers.Shift) && TryScrollSinglePageHorizontal(-GetKeyboardScrollStep(viewModel)))
                    {
                        return;
                    }

                    await viewModel.GoPreviousAsync();
                    break;
            }
        }
        catch (Exception exception)
        {
            viewModel.ReportUnexpectedUiException(exception);
        }
    }

    private async void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (DataContext is not ReaderViewModel viewModel)
        {
            return;
        }

        try
        {
            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                e.Handled = true;
                await viewModel.ChangeZoomByWheelAsync(e.Delta.Y);
                return;
            }

            if (!viewModel.IsSinglePage)
            {
                if (!viewModel.IsContinuousVertical)
                {
                    return;
                }

                e.Handled = true;
                if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                {
                    ScrollContinuousBy(-e.Delta.Y * GetWheelScrollStep(viewModel), 0);
                    return;
                }

                ScrollContinuousBy(0, -e.Delta.Y * GetWheelScrollStep(viewModel));
                return;
            }

            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                e.Handled = true;
                TryScrollSinglePageHorizontal(-e.Delta.Y * GetWheelScrollStep(viewModel));
                return;
            }

            e.Handled = true;
            if (e.Delta.Y < 0)
            {
                if (CanScrollSinglePageDown)
                {
                    ScrollSinglePageBy(GetWheelScrollStep(viewModel));
                    return;
                }

                await viewModel.GoNextAsync();
                return;
            }

            if (e.Delta.Y > 0)
            {
                if (CanScrollSinglePageUp)
                {
                    ScrollSinglePageBy(-GetWheelScrollStep(viewModel));
                    return;
                }

                await viewModel.GoPreviousAsync();
            }
        }
        catch (Exception exception)
        {
            viewModel.ReportUnexpectedUiException(exception);
        }
    }

    private void OnContinuousScrollViewerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (DataContext is not ReaderViewModel viewModel
            || !viewModel.IsContinuousVertical)
        {
            return;
        }

        if (e.Property == ScrollViewer.OffsetProperty)
        {
            viewModel.QueueSaveContinuousProgress();
            return;
        }

        if (e.Property == BoundsProperty || e.Property == ScrollViewer.ViewportProperty)
        {
            QueueContinuousViewportLayoutRefresh(viewModel);
        }
    }

    private void QueueContinuousViewportLayoutRefresh(ReaderViewModel viewModel)
    {
        var refreshVersion = ++continuousViewportRefreshVersion;
        Dispatcher.UIThread.Post(
            () =>
            {
                if (refreshVersion != continuousViewportRefreshVersion
                    || DataContext is not ReaderViewModel currentViewModel
                    || !ReferenceEquals(currentViewModel, viewModel)
                    || !currentViewModel.IsContinuousVertical)
                {
                    return;
                }

                currentViewModel.RefreshContinuousViewportLayout();
            },
            DispatcherPriority.Background);
    }

    private ScrollViewer? GetActiveSinglePageScrollViewer()
    {
        return singlePageScrollViewer;
    }

    private bool HandleContinuousKey(KeyEventArgs e, ReaderViewModel viewModel)
    {
        return e.Key switch
        {
            Key.Space => ScrollContinuousBy(0, GetContinuousKeyboardPageStep(viewModel)),
            Key.Down => ScrollContinuousBy(0, GetKeyboardScrollStep(viewModel)),
            Key.Up => ScrollContinuousBy(0, -GetKeyboardScrollStep(viewModel)),
            Key.Right => ScrollContinuousBy(GetKeyboardScrollStep(viewModel), 0),
            Key.Left => ScrollContinuousBy(-GetKeyboardScrollStep(viewModel), 0),
            _ => false
        };
    }

    private double GetContinuousKeyboardPageStep(ReaderViewModel viewModel)
    {
        var viewportHeight = continuousScrollViewer?.Viewport.Height ?? 0;
        var baseStep = viewportHeight > 0
            ? viewportHeight * KeyboardPageScrollRatio
            : KeyboardScrollStep;

        return baseStep * viewModel.ScrollSpeedMultiplier;
    }

    private static double GetKeyboardScrollStep(ReaderViewModel viewModel)
    {
        return KeyboardScrollStep * viewModel.ScrollSpeedMultiplier;
    }

    private static double GetWheelScrollStep(ReaderViewModel viewModel)
    {
        return WheelScrollStep * viewModel.ScrollSpeedMultiplier;
    }

    private bool TryScrollSinglePageHorizontal(double deltaX)
    {
        var scrollViewer = GetActiveSinglePageScrollViewer();
        if (scrollViewer is null)
        {
            return false;
        }

        return ScrollViewerBy(scrollViewer, deltaX, 0);
    }

    private bool ScrollContinuousBy(double deltaX, double deltaY)
    {
        if (continuousScrollViewer is null)
        {
            return false;
        }

        return ScrollViewerBy(continuousScrollViewer, deltaX, deltaY);
    }

    private static bool ScrollViewerBy(ScrollViewer scrollViewer, double deltaX, double deltaY)
    {
        var maxX = GetMaxHorizontalOffset(scrollViewer);
        var maxY = GetMaxVerticalOffset(scrollViewer);
        var nextX = Math.Clamp(scrollViewer.Offset.X + deltaX, 0, maxX);
        var nextY = Math.Clamp(scrollViewer.Offset.Y + deltaY, 0, maxY);

        if (Math.Abs(nextX - scrollViewer.Offset.X) < EdgeTolerance
            && Math.Abs(nextY - scrollViewer.Offset.Y) < EdgeTolerance)
        {
            return false;
        }

        scrollViewer.Offset = new Vector(nextX, nextY);
        return true;
    }

    private void OnSinglePageScrollViewerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (DataContext is not ReaderViewModel viewModel || !viewModel.IsSinglePage)
        {
            return;
        }

        if (e.Property == BoundsProperty || e.Property == ScrollViewer.ViewportProperty)
        {
            viewModel.RefreshSinglePageViewportLayout();
        }
    }

    private static void ResetScrollViewer(ScrollViewer? scrollViewer)
    {
        if (scrollViewer is not null)
        {
            scrollViewer.Offset = new Vector(0, 0);
        }
    }

    private static double GetMaxVerticalOffset(ScrollViewer scrollViewer)
    {
        return Math.Max(0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);
    }

    private static double GetMaxHorizontalOffset(ScrollViewer scrollViewer)
    {
        return Math.Max(0, scrollViewer.Extent.Width - scrollViewer.Viewport.Width);
    }
}
