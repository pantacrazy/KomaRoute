using System.Text.Json;
using MangaReader.Application.Abstractions;
using MangaReader.Domain.Entities;
using MangaReader.Domain.ValueObjects;

namespace MangaReader.Infrastructure.Persistence;

public sealed class JsonReadingProgressStore : IReadingProgressStore
{
    public const string DefaultFileName = "reading-progress.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string filePath;
    private readonly SemaphoreSlim gate;

    public JsonReadingProgressStore()
        : this(Path.Combine(LocalApplicationDataPath.GetDefaultDataDirectory(), DefaultFileName))
    {
    }

    public JsonReadingProgressStore(string filePath)
    {
        this.filePath = filePath;
        gate = AtomicJsonFile.GetGate(filePath);
    }

    public async Task<ReadingProgress?> GetAsync(
        ComicBookId comicBookId,
        CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var document = await ReadDocumentAsync(cancellationToken);

            return document.ProgressByComicId.TryGetValue(comicBookId.Value, out var item)
                ? item.TryToReadingProgress()
                : null;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task SaveAsync(
        ReadingProgress progress,
        CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var document = await ReadDocumentAsync(cancellationToken);

            document.ProgressByComicId[progress.ComicBookId.Value] = new ReadingProgressItem
            {
                ComicBookId = progress.ComicBookId.Value,
                LastPageIndex = progress.LastPageIndex.Value,
                ContinuousPageIndex = progress.ContinuousPosition?.PageIndex.Value,
                ContinuousRelativeOffset = progress.ContinuousPosition?.RelativeOffset,
                UpdatedAt = progress.UpdatedAt
            };

            await WriteDocumentAsync(document, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<ReadingProgressDocument> ReadDocumentAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(filePath))
        {
            return new ReadingProgressDocument();
        }

        try
        {
            await using var stream = File.OpenRead(filePath);
            var document = await JsonSerializer.DeserializeAsync<ReadingProgressDocument>(
                stream,
                JsonOptions,
                cancellationToken);

            return document?.Normalize() ?? new ReadingProgressDocument();
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            return new ReadingProgressDocument();
        }
    }

    private async Task WriteDocumentAsync(
        ReadingProgressDocument document,
        CancellationToken cancellationToken)
    {
        await AtomicJsonFile.WriteAsync(
            filePath,
            (stream, token) => JsonSerializer.SerializeAsync(stream, document, JsonOptions, token),
            cancellationToken);
    }

    private sealed class ReadingProgressDocument
    {
        public Dictionary<string, ReadingProgressItem> ProgressByComicId { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public ReadingProgressDocument Normalize()
        {
            ProgressByComicId ??= new Dictionary<string, ReadingProgressItem>(StringComparer.OrdinalIgnoreCase);
            ProgressByComicId = ProgressByComicId
                .Where(pair => !string.IsNullOrWhiteSpace(pair.Key) && pair.Value.TryToReadingProgress() is not null)
                .ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase);

            return this;
        }
    }

    private sealed class ReadingProgressItem
    {
        public string ComicBookId { get; set; } = string.Empty;

        public int LastPageIndex { get; set; }

        public int? ContinuousPageIndex { get; set; }

        public double? ContinuousRelativeOffset { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }

        public ReadingProgress? TryToReadingProgress()
        {
            if (string.IsNullOrWhiteSpace(ComicBookId) || LastPageIndex < 0)
            {
                return null;
            }

            try
            {
                return new ReadingProgress(
                    new ComicBookId(ComicBookId),
                    new PageIndex(LastPageIndex),
                    UpdatedAt,
                    ToContinuousReadingPosition());
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public ContinuousReadingPosition? ToContinuousReadingPosition()
        {
            if (ContinuousPageIndex is null
                || ContinuousRelativeOffset is null
                || ContinuousPageIndex < 0
                || double.IsNaN(ContinuousRelativeOffset.Value)
                || double.IsInfinity(ContinuousRelativeOffset.Value))
            {
                return null;
            }

            return new ContinuousReadingPosition(
                new PageIndex(ContinuousPageIndex.Value),
                ContinuousRelativeOffset.Value);
        }
    }
}
