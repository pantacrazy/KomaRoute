using MangaReader.Application.Abstractions;
using MangaReader.Domain.Entities;
using MangaReader.Domain.ValueObjects;

namespace MangaReader.Application.UseCases;

public sealed class GetReadingProgressUseCase
{
    private readonly IReadingProgressStore readingProgressStore;

    public GetReadingProgressUseCase(IReadingProgressStore readingProgressStore)
    {
        this.readingProgressStore = readingProgressStore;
    }

    public Task<ReadingProgress?> ExecuteAsync(
        ComicBookId comicBookId,
        CancellationToken cancellationToken)
    {
        return readingProgressStore.GetAsync(comicBookId, cancellationToken);
    }
}
