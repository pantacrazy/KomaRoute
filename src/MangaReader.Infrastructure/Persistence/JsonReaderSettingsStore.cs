using System.Text.Json;
using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;
using MangaReader.Domain.Enums;

namespace MangaReader.Infrastructure.Persistence;

public sealed class JsonReaderSettingsStore : IReaderSettingsStore
{
    public const string DefaultFileName = "reader-settings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string filePath;
    private readonly SemaphoreSlim gate;

    public JsonReaderSettingsStore()
        : this(Path.Combine(LocalApplicationDataPath.GetDefaultDataDirectory(), DefaultFileName))
    {
    }

    public JsonReaderSettingsStore(string filePath)
    {
        this.filePath = filePath;
        gate = AtomicJsonFile.GetGate(filePath);
    }

    public string FilePath => filePath;

    public async Task<ReaderSettings> GetAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(filePath))
            {
                return ReaderSettings.Default;
            }

            try
            {
                await using var stream = File.OpenRead(filePath);
                var document = await JsonSerializer.DeserializeAsync<ReaderSettingsDocument>(
                    stream,
                    JsonOptions,
                    cancellationToken);

                return document?.ToReaderSettings() ?? ReaderSettings.Default;
            }
            catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException or ArgumentException)
            {
                return ReaderSettings.Default;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task SaveAsync(
        ReaderSettings settings,
        CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);

        try
        {
            var document = ReaderSettingsDocument.From(settings);
            await AtomicJsonFile.WriteAsync(
                filePath,
                (stream, token) => JsonSerializer.SerializeAsync(stream, document, JsonOptions, token),
                cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    public WindowPlacement? GetWindowPlacementSync()
    {
        if (!File.Exists(filePath))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(filePath);
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.TryGetProperty("WindowPlacement", out var placementElement))
            {
                return new WindowPlacement(
                    placementElement.TryGetProperty("Width", out var width) ? width.GetDouble() : WindowPlacement.DefaultWidth,
                    placementElement.TryGetProperty("Height", out var height) ? height.GetDouble() : WindowPlacement.DefaultHeight,
                    placementElement.TryGetProperty("PositionX", out var posX) && posX.ValueKind == JsonValueKind.Number ? posX.GetDouble() : null,
                    placementElement.TryGetProperty("PositionY", out var posY) && posY.ValueKind == JsonValueKind.Number ? posY.GetDouble() : null,
                    placementElement.TryGetProperty("IsMaximized", out var isMax) && isMax.GetBoolean());
            }
        }
        catch
        {
            // Silently return null on any error
        }

        return null;
    }

    public async Task SaveWindowPlacementAsync(WindowPlacement placement, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);

        try
        {
            ReaderSettingsDocument? document;

            if (File.Exists(filePath))
            {
                try
                {
                    var json = await File.ReadAllTextAsync(filePath, cancellationToken);
                    document = JsonSerializer.Deserialize<ReaderSettingsDocument>(json, JsonOptions);
                }
                catch
                {
                    document = null;
                }
            }
            else
            {
                document = null;
            }

            document ??= new ReaderSettingsDocument();
            document.WindowPlacement = WindowPlacementDocument.From(placement);

            await AtomicJsonFile.WriteAsync(
                filePath,
                (stream, token) => JsonSerializer.SerializeAsync(stream, document!, JsonOptions, token),
                cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private sealed class ReaderSettingsDocument
    {
        public ComicSourceDocument? LastOpenedSource { get; set; }

        public PageFitMode PageFitMode { get; set; } = PageFitMode.FitToScreen;

        public ReadingDirection ReadingDirection { get; set; } = ReadingDirection.LeftToRight;

        public ReadingViewMode ReadingViewMode { get; set; } = ReadingViewMode.SinglePage;

        public int ZoomPercentage { get; set; } = ReaderSettings.DefaultZoomPercentage;

        public int ScrollSpeedPercentage { get; set; } = ReaderSettings.DefaultScrollSpeedPercentage;

        public WindowPlacementDocument? WindowPlacement { get; set; }

        public List<RecentComicDocument> RecentComics { get; set; } = new();

        public ReaderSettings ToReaderSettings()
        {
            var lastOpenedSource = LastOpenedSource?.TryToComicSource();
            var recentComics = (RecentComics ?? new List<RecentComicDocument>())
                .Select(TryToRecentComic)
                .Where(recentComic => recentComic is not null)
                .Select(recentComic => recentComic!)
                .ToArray();

            return new ReaderSettings(
                lastOpenedSource,
                Enum.IsDefined(PageFitMode) ? PageFitMode : PageFitMode.FitToScreen,
                Enum.IsDefined(ReadingDirection) ? ReadingDirection : ReadingDirection.LeftToRight,
                Enum.IsDefined(ReadingViewMode) ? ReadingViewMode : ReadingViewMode.SinglePage,
                ZoomPercentage,
                ScrollSpeedPercentage,
                WindowPlacement?.TryToWindowPlacement(),
                recentComics);
        }

        private static RecentComic? TryToRecentComic(RecentComicDocument recentComic)
        {
            var source = recentComic.Source?.TryToComicSource();
            if (source is null)
            {
                return null;
            }

            var displayName = string.IsNullOrWhiteSpace(recentComic.DisplayName)
                ? source.Location
                : recentComic.DisplayName;

            try
            {
                return new RecentComic(source, displayName, recentComic.LastOpenedAt);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static ReaderSettingsDocument From(ReaderSettings settings)
        {
            return new ReaderSettingsDocument
            {
                LastOpenedSource = settings.LastOpenedSource is null
                    ? null
                    : ComicSourceDocument.From(settings.LastOpenedSource),
                PageFitMode = settings.PageFitMode,
                ReadingDirection = settings.ReadingDirection,
                ReadingViewMode = settings.ReadingViewMode,
                ZoomPercentage = settings.ZoomPercentage,
                ScrollSpeedPercentage = settings.ScrollSpeedPercentage,
                WindowPlacement = settings.WindowPlacement is null
                    ? null
                    : WindowPlacementDocument.From(settings.WindowPlacement),
                RecentComics = settings.RecentComics
                    .Select(RecentComicDocument.From)
                    .ToList()
            };
        }
    }

    private sealed class WindowPlacementDocument
    {
        public double Width { get; set; } = WindowPlacement.DefaultWidth;

        public double Height { get; set; } = WindowPlacement.DefaultHeight;

        public double? PositionX { get; set; }

        public double? PositionY { get; set; }

        public bool IsMaximized { get; set; }

        public WindowPlacement? TryToWindowPlacement()
        {
            try
            {
                return new WindowPlacement(
                    Width,
                    Height,
                    PositionX,
                    PositionY,
                    IsMaximized);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static WindowPlacementDocument From(WindowPlacement placement)
        {
            return new WindowPlacementDocument
            {
                Width = placement.Width,
                Height = placement.Height,
                PositionX = placement.PositionX,
                PositionY = placement.PositionY,
                IsMaximized = placement.IsMaximized
            };
        }
    }

    private sealed class RecentComicDocument
    {
        public ComicSourceDocument? Source { get; set; }

        public string DisplayName { get; set; } = string.Empty;

        public DateTimeOffset LastOpenedAt { get; set; }

        public static RecentComicDocument From(RecentComic recentComic)
        {
            return new RecentComicDocument
            {
                Source = ComicSourceDocument.From(recentComic.Source),
                DisplayName = recentComic.DisplayName,
                LastOpenedAt = recentComic.LastOpenedAt
            };
        }
    }

    private sealed class ComicSourceDocument
    {
        public ComicSourceKind Kind { get; set; }

        public string Location { get; set; } = string.Empty;

        public ComicSource? TryToComicSource()
        {
            if (!Enum.IsDefined(Kind) || string.IsNullOrWhiteSpace(Location))
            {
                return null;
            }

            try
            {
                return new ComicSource(Kind, Location);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static ComicSourceDocument From(ComicSource source)
        {
            return new ComicSourceDocument
            {
                Kind = source.Kind,
                Location = source.Location
            };
        }
    }
}
