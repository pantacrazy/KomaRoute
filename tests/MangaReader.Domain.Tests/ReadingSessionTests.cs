using MangaReader.Domain.Entities;
using MangaReader.Domain.Enums;
using MangaReader.Domain.ValueObjects;
using Xunit;

namespace MangaReader.Domain.Tests;

public sealed class ReadingSessionTests
{
    [Fact]
    public void NewSession_StartsAtProvidedPage()
    {
        var comicBook = CreateComicBook(pageCount: 3);

        var session = new ReadingSession(comicBook, new PageIndex(1), ReadingDirection.RightToLeft);

        Assert.Equal(1, session.CurrentPageIndex.Value);
        Assert.Equal(2, session.CurrentPage.Index.DisplayNumber);
        Assert.Equal(ReadingDirection.RightToLeft, session.ReadingDirection);
    }

    [Fact]
    public void GoNext_WhenAtLastPage_RemainsAtLastPage()
    {
        var comicBook = CreateComicBook(pageCount: 2);
        var session = new ReadingSession(comicBook, new PageIndex(1));

        var next = session.GoNext();

        Assert.Equal(1, next.CurrentPageIndex.Value);
        Assert.False(next.CanGoNext);
    }

    [Fact]
    public void GoPrevious_WhenAtFirstPage_RemainsAtFirstPage()
    {
        var comicBook = CreateComicBook(pageCount: 2);
        var session = new ReadingSession(comicBook, new PageIndex(0));

        var previous = session.GoPrevious();

        Assert.Equal(0, previous.CurrentPageIndex.Value);
        Assert.False(previous.CanGoPrevious);
    }

    [Fact]
    public void NewSession_WithOutOfRangePage_Throws()
    {
        var comicBook = CreateComicBook(pageCount: 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => new ReadingSession(comicBook, new PageIndex(2)));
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
}
