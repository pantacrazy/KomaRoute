using MangaReader.Domain.ValueObjects;

namespace MangaReader.Domain.Entities;

public sealed class ReadingProgress
{
    public ReadingProgress(
        ComicBookId comicBookId,
        PageIndex lastPageIndex,
        DateTimeOffset updatedAt,
        ContinuousReadingPosition? continuousPosition = null)
    {
        ComicBookId = comicBookId;
        LastPageIndex = lastPageIndex;
        UpdatedAt = updatedAt;
        ContinuousPosition = continuousPosition;
    }

    public ComicBookId ComicBookId { get; }

    public PageIndex LastPageIndex { get; }

    public ContinuousReadingPosition? ContinuousPosition { get; }

    public DateTimeOffset UpdatedAt { get; }
}
