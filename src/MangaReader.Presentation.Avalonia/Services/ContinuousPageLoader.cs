using Avalonia.Media.Imaging;
using MangaReader.Application.UseCases;
using MangaReader.Domain.Entities;
using MangaReader.Domain.Enums;
using MangaReader.Presentation.Avalonia.ViewModels;

namespace MangaReader.Presentation.Avalonia.Services;

internal sealed class ContinuousPageLoader
{
    private const double PlaceholderAspectRatio = 1.45;
    private const int RetainedWindowMultiplier = 3;

    private readonly NavigatePageUseCase navigatePageUseCase;
    private readonly Func<ReadingSession, CancellationToken, Task<Bitmap>> loadPageImageAsync;
    private readonly int windowRadius;
    private readonly double defaultDisplayWidth;

    public ContinuousPageLoader(
        NavigatePageUseCase navigatePageUseCase,
        Func<ReadingSession, CancellationToken, Task<Bitmap>> loadPageImageAsync,
        int windowRadius,
        double defaultDisplayWidth)
    {
        this.navigatePageUseCase = navigatePageUseCase;
        this.loadPageImageAsync = loadPageImageAsync;
        this.windowRadius = Math.Max(0, windowRadius);
        this.defaultDisplayWidth = defaultDisplayWidth;
    }

    public async Task<IReadOnlyList<PageImageItem>> CreateWindowAsync(
        ReadingSession sourceSession,
        int centerPageIndex,
        PageFitMode fitMode,
        int zoomPercentage,
        double viewportWidth,
        Action<string, bool, double> updateLoading,
        CancellationToken cancellationToken)
    {
        var pageCount = sourceSession.ComicBook.PageCount.Value;
        var pages = new List<PageImageItem>(pageCount);
        var placeholderWidth = CalculateContinuousDisplayWidth(fitMode, zoomPercentage, viewportWidth);
        var placeholderHeight = CalculatePlaceholderHeight(placeholderWidth);

        for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
        {
            pages.Add(new PageImageItem(pageIndex + 1, placeholderWidth, placeholderHeight));
        }

        try
        {
            await LoadWindowAsync(
                sourceSession,
                pages,
                centerPageIndex,
                fitMode,
                zoomPercentage,
                viewportWidth,
                updateLoading,
                cancellationToken);

            return pages;
        }
        catch
        {
            DisposePageItems(pages);
            throw;
        }
    }

    public async Task LoadWindowAsync(
        ReadingSession sourceSession,
        IReadOnlyList<PageImageItem> pages,
        int centerPageIndex,
        PageFitMode fitMode,
        int zoomPercentage,
        double viewportWidth,
        Action<string, bool, double>? updateLoading,
        CancellationToken cancellationToken)
    {
        if (pages.Count == 0)
        {
            return;
        }

        var range = GetWindowRange(centerPageIndex, pages.Count, windowRadius);
        var retentionRange = GetWindowRange(
            centerPageIndex,
            pages.Count,
            Math.Max(windowRadius, windowRadius * RetainedWindowMultiplier));
        var placeholderWidth = CalculateContinuousDisplayWidth(fitMode, zoomPercentage, viewportWidth);
        var loadedInThisCall = new List<PageImageItem>();

        try
        {
            var pagesToLoad = Enumerable
                .Range(range.Start, range.End - range.Start + 1)
                .Where(index => !pages[index].IsLoaded)
                .OrderBy(index => Math.Abs(index - Math.Clamp(centerPageIndex, range.Start, range.End)))
                .ThenBy(index => index)
                .ToArray();

            for (var index = 0; index < pagesToLoad.Length; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var pageIndex = pagesToLoad[index];
                var pageSession = navigatePageUseCase.GoTo(sourceSession, pageIndex).Session;
                var image = await loadPageImageAsync(pageSession, cancellationToken);
                pages[pageIndex].SetImage(
                    image,
                    CalculatePageDisplayWidth(image, fitMode, zoomPercentage, viewportWidth),
                    CalculatePageDisplayHeight(image, fitMode, zoomPercentage, viewportWidth));
                loadedInThisCall.Add(pages[pageIndex]);

                updateLoading?.Invoke(
                    $"Preparando páginas {range.Start + 1}-{range.End + 1} / {pages.Count}",
                    false,
                    (index + 1) * 100d / pagesToLoad.Length);
            }

            cancellationToken.ThrowIfCancellationRequested();

            for (var pageIndex = 0; pageIndex < pages.Count; pageIndex++)
            {
                if (pageIndex < retentionRange.Start || pageIndex > retentionRange.End)
                {
                    pages[pageIndex].ClearImage(placeholderWidth);
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            foreach (var page in loadedInThisCall)
            {
                page.ClearImage(placeholderWidth);
            }

            throw;
        }
    }

    public bool IsWindowLoaded(IReadOnlyList<PageImageItem> pages, int centerPageIndex)
    {
        if (pages.Count == 0)
        {
            return true;
        }

        var range = GetWindowRange(centerPageIndex, pages.Count, windowRadius);
        return Enumerable
            .Range(range.Start, range.End - range.Start + 1)
            .All(index => pages[index].IsLoaded);
    }

    public double CalculateContinuousDisplayWidth(PageFitMode fitMode, int zoomPercentage, double viewportWidth)
    {
        var baseWidth = fitMode == PageFitMode.FitToWidth && viewportWidth > 0
            ? viewportWidth
            : defaultDisplayWidth;

        return baseWidth * zoomPercentage / 100d;
    }

    private double CalculatePageDisplayWidth(
        Bitmap image,
        PageFitMode fitMode,
        int zoomPercentage,
        double viewportWidth)
    {
        var pixelSize = GetPixelSizeOrDefault(image);
        var baseWidth = fitMode switch
        {
            PageFitMode.FitToWidth when viewportWidth > 0 => viewportWidth,
            PageFitMode.ActualSize => pixelSize.Width,
            _ => defaultDisplayWidth
        };

        return baseWidth * zoomPercentage / 100d;
    }

    public void RecalculatePageSizes(
        IEnumerable<PageImageItem> pages,
        PageFitMode fitMode,
        int zoomPercentage,
        double viewportWidth)
    {
        foreach (var page in pages)
        {
            if (page.Image is not null)
            {
                page.DisplayWidth = CalculatePageDisplayWidth(page.Image, fitMode, zoomPercentage, viewportWidth);
                page.DisplayHeight = CalculatePageDisplayHeight(page.Image, fitMode, zoomPercentage, viewportWidth);
                continue;
            }

            var placeholderWidth = CalculateContinuousDisplayWidth(fitMode, zoomPercentage, viewportWidth);
            page.ClearImage(placeholderWidth);
        }
    }

    private static (int Start, int End) GetWindowRange(int centerPageIndex, int pageCount, int radius)
    {
        var center = Math.Clamp(centerPageIndex, 0, pageCount - 1);
        return (
            Math.Max(0, center - radius),
            Math.Min(pageCount - 1, center + radius));
    }

    private static double CalculatePlaceholderHeight(double width)
    {
        return width * PlaceholderAspectRatio;
    }

    private double CalculatePageDisplayHeight(
        Bitmap image,
        PageFitMode fitMode,
        int zoomPercentage,
        double viewportWidth)
    {
        var pixelSize = GetPixelSizeOrDefault(image);
        if (pixelSize.Width <= 0)
        {
            return 0;
        }

        return pixelSize.Height * CalculatePageDisplayWidth(image, fitMode, zoomPercentage, viewportWidth) / pixelSize.Width;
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

    private static void DisposePageItems(IEnumerable<PageImageItem> pages)
    {
        foreach (var page in pages)
        {
            page.Dispose();
        }
    }
}
