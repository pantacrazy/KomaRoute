using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;
using MangaReader.Domain.Entities;
using MangaReader.Domain.Enums;
using MangaReader.Domain.ValueObjects;

namespace MangaReader.Application.UseCases;

public sealed class OpenComicUseCase
{
    private readonly IComicSourceReader comicSourceReader;
    private readonly IReadingProgressStore readingProgressStore;

    public OpenComicUseCase(
        IComicSourceReader comicSourceReader,
        IReadingProgressStore readingProgressStore)
    {
        this.comicSourceReader = comicSourceReader;
        this.readingProgressStore = readingProgressStore;
    }

    public async Task<ReadingSession> ExecuteAsync(
        ComicSource source,
        CancellationToken cancellationToken,
        ReadingDirection readingDirection = ReadingDirection.LeftToRight)
    {
        var comicBook = await comicSourceReader.OpenAsync(source, cancellationToken);
        var progress = await readingProgressStore.GetAsync(comicBook.Id, cancellationToken);
        var initialPageIndex = ResolveInitialPageIndex(comicBook, progress);

        return new ReadingSession(comicBook, initialPageIndex, readingDirection);
    }

    private static PageIndex ResolveInitialPageIndex(ComicBook comicBook, ReadingProgress? progress)
    {
        if (progress is null)
        {
            return new PageIndex(0);
        }

        if (progress.LastPageIndex.IsWithin(comicBook.PageCount))
        {
            return progress.LastPageIndex;
        }

        return new PageIndex(0);
    }
}
