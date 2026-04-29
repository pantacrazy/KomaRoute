using MangaReader.Domain.Entities;
using MangaReader.Domain.ValueObjects;

namespace MangaReader.Application.Abstractions;

public interface IReadingProgressStore
{
    Task<ReadingProgress?> GetAsync(ComicBookId comicBookId, CancellationToken cancellationToken);

    Task SaveAsync(ReadingProgress progress, CancellationToken cancellationToken);
}
