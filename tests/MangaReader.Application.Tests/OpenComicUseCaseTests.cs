using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;
using MangaReader.Application.UseCases;
using MangaReader.Domain.Entities;
using MangaReader.Domain.ValueObjects;
using Xunit;

namespace MangaReader.Application.Tests;

public sealed class OpenComicUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WhenProgressExists_ResumesAtSavedPage()
    {
        var comicBook = CreateComicBook(pageCount: 3);
        var reader = new StubComicSourceReader(comicBook);
        var progressStore = new InMemoryReadingProgressStore(
            new ReadingProgress(comicBook.Id, new PageIndex(2), DateTimeOffset.UtcNow));
        var useCase = new OpenComicUseCase(reader, progressStore);

        var session = await useCase.ExecuteAsync(
            new ComicSource(ComicSourceKind.Folder, "C:\\Comics\\Example"),
            CancellationToken.None);

        Assert.Equal(2, session.CurrentPageIndex.Value);
    }

    [Fact]
    public async Task ExecuteAsync_WhenProgressIsOutOfRange_StartsAtFirstPage()
    {
        var comicBook = CreateComicBook(pageCount: 2);
        var reader = new StubComicSourceReader(comicBook);
        var progressStore = new InMemoryReadingProgressStore(
            new ReadingProgress(comicBook.Id, new PageIndex(5), DateTimeOffset.UtcNow));
        var useCase = new OpenComicUseCase(reader, progressStore);

        var session = await useCase.ExecuteAsync(
            new ComicSource(ComicSourceKind.Cbz, "C:\\Comics\\Example.cbz"),
            CancellationToken.None);

        Assert.Equal(0, session.CurrentPageIndex.Value);
    }

    private static ComicBook CreateComicBook(int pageCount)
    {
        var pages = Enumerable
            .Range(0, pageCount)
            .Select(index => new ComicPage(
                new PageId($"page-{index}"),
                new PageIndex(index),
                $"Page {index + 1}"));

        return new ComicBook(new ComicBookId("comic-1"), "Test Comic", pages);
    }

    private sealed class StubComicSourceReader : IComicSourceReader
    {
        private readonly ComicBook comicBook;

        public StubComicSourceReader(ComicBook comicBook)
        {
            this.comicBook = comicBook;
        }

        public Task<ComicBook> OpenAsync(ComicSource source, CancellationToken cancellationToken)
        {
            return Task.FromResult(comicBook);
        }
    }

    private sealed class InMemoryReadingProgressStore : IReadingProgressStore
    {
        private readonly ReadingProgress? progress;

        public InMemoryReadingProgressStore(ReadingProgress? progress)
        {
            this.progress = progress;
        }

        public Task<ReadingProgress?> GetAsync(ComicBookId comicBookId, CancellationToken cancellationToken)
        {
            return Task.FromResult(progress);
        }

        public Task SaveAsync(ReadingProgress progress, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
