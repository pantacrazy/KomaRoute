using MangaReader.Application.UseCases;
using MangaReader.Domain.Entities;
using MangaReader.Domain.Enums;
using MangaReader.Domain.ValueObjects;
using Xunit;

namespace MangaReader.Application.Tests;

public sealed class NavigatePageUseCaseTests
{
    [Fact]
    public void GoNext_WhenNextPageExists_ReturnsUpdatedSessionAndState()
    {
        var session = CreateSession(currentPageIndex: 0, pageCount: 3);
        var useCase = new NavigatePageUseCase();

        var result = useCase.GoNext(session);

        Assert.True(result.PageChanged);
        Assert.True(result.RequestedPageWasValid);
        Assert.Equal(1, result.Session.CurrentPageIndex.Value);
        Assert.Equal(1, result.State.CurrentPageIndex);
        Assert.Equal(2, result.State.CurrentPageNumber);
        Assert.Equal(3, result.State.TotalPages);
        Assert.True(result.State.CanGoNext);
        Assert.True(result.State.CanGoPrevious);
    }

    [Fact]
    public void GoNext_WhenAtLastPage_DoesNotMove()
    {
        var session = CreateSession(currentPageIndex: 2, pageCount: 3);
        var useCase = new NavigatePageUseCase();

        var result = useCase.GoNext(session);

        Assert.False(result.PageChanged);
        Assert.True(result.RequestedPageWasValid);
        Assert.Same(session, result.Session);
        Assert.Equal(2, result.State.CurrentPageIndex);
        Assert.False(result.State.CanGoNext);
    }

    [Fact]
    public void GoPrevious_WhenPreviousPageExists_ReturnsUpdatedSessionAndState()
    {
        var session = CreateSession(currentPageIndex: 2, pageCount: 3);
        var useCase = new NavigatePageUseCase();

        var result = useCase.GoPrevious(session);

        Assert.True(result.PageChanged);
        Assert.Equal(1, result.Session.CurrentPageIndex.Value);
        Assert.Equal(2, result.State.CurrentPageNumber);
    }

    [Fact]
    public void GoPrevious_WhenAtFirstPage_DoesNotMove()
    {
        var session = CreateSession(currentPageIndex: 0, pageCount: 3);
        var useCase = new NavigatePageUseCase();

        var result = useCase.GoPrevious(session);

        Assert.False(result.PageChanged);
        Assert.Same(session, result.Session);
        Assert.False(result.State.CanGoPrevious);
    }

    [Fact]
    public void GoTo_WhenIndexIsValid_ReturnsRequestedPage()
    {
        var session = CreateSession(currentPageIndex: 0, pageCount: 3);
        var useCase = new NavigatePageUseCase();

        var result = useCase.GoTo(session, zeroBasedPageIndex: 2);

        Assert.True(result.PageChanged);
        Assert.True(result.RequestedPageWasValid);
        Assert.Equal(2, result.Session.CurrentPageIndex.Value);
        Assert.Equal(3, result.State.CurrentPageNumber);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void GoTo_WhenIndexIsInvalid_DoesNotMove(int requestedIndex)
    {
        var session = CreateSession(currentPageIndex: 1, pageCount: 3);
        var useCase = new NavigatePageUseCase();

        var result = useCase.GoTo(session, requestedIndex);

        Assert.False(result.PageChanged);
        Assert.False(result.RequestedPageWasValid);
        Assert.Same(session, result.Session);
        Assert.Equal(1, result.State.CurrentPageIndex);
    }

    [Fact]
    public void Navigation_PreservesReadingDirectionForFutureMangaMode()
    {
        var session = CreateSession(
            currentPageIndex: 0,
            pageCount: 3,
            readingDirection: ReadingDirection.RightToLeft);
        var useCase = new NavigatePageUseCase();

        var result = useCase.GoNext(session);

        Assert.Equal(ReadingDirection.RightToLeft, result.Session.ReadingDirection);
        Assert.Equal(ReadingDirection.RightToLeft, result.State.ReadingDirection);
    }

    [Fact]
    public void GetReadingState_ReturnsUiConsumableStateWithoutUiTypes()
    {
        var session = CreateSession(currentPageIndex: 1, pageCount: 3);
        var useCase = new GetReadingStateUseCase();

        var state = useCase.Execute(session);

        Assert.Equal("Test Comic", state.ComicTitle);
        Assert.Equal("Page 2", state.CurrentPageDisplayName);
        Assert.Equal(1, state.CurrentPageIndex);
        Assert.Equal(2, state.CurrentPageNumber);
        Assert.Equal(3, state.TotalPages);
        Assert.True(state.CanGoNext);
        Assert.True(state.CanGoPrevious);
    }

    private static ReadingSession CreateSession(
        int currentPageIndex,
        int pageCount,
        ReadingDirection readingDirection = ReadingDirection.LeftToRight)
    {
        var pages = Enumerable
            .Range(0, pageCount)
            .Select(index => new ComicPage(
                new PageId($"page-{index}"),
                new PageIndex(index),
                $"Page {index + 1}"));

        var comicBook = new ComicBook(new ComicBookId("comic-1"), "Test Comic", pages);

        return new ReadingSession(comicBook, new PageIndex(currentPageIndex), readingDirection);
    }
}
