using MangaReader.Domain.Entities;
using MangaReader.Domain.Enums;
using MangaReader.Domain.ValueObjects;

namespace MangaReader.Application.Models;

public sealed class ReadingState
{
    private ReadingState(
        ComicBookId comicBookId,
        string comicTitle,
        PageId currentPageId,
        string currentPageDisplayName,
        int currentPageIndex,
        int currentPageNumber,
        int totalPages,
        bool canGoNext,
        bool canGoPrevious,
        ReadingDirection readingDirection)
    {
        ComicBookId = comicBookId;
        ComicTitle = comicTitle;
        CurrentPageId = currentPageId;
        CurrentPageDisplayName = currentPageDisplayName;
        CurrentPageIndex = currentPageIndex;
        CurrentPageNumber = currentPageNumber;
        TotalPages = totalPages;
        CanGoNext = canGoNext;
        CanGoPrevious = canGoPrevious;
        ReadingDirection = readingDirection;
    }

    public ComicBookId ComicBookId { get; }

    public string ComicTitle { get; }

    public PageId CurrentPageId { get; }

    public string CurrentPageDisplayName { get; }

    public int CurrentPageIndex { get; }

    public int CurrentPageNumber { get; }

    public int TotalPages { get; }

    public bool CanGoNext { get; }

    public bool CanGoPrevious { get; }

    public ReadingDirection ReadingDirection { get; }

    public static ReadingState FromSession(ReadingSession session)
    {
        return new ReadingState(
            session.ComicBook.Id,
            session.ComicBook.Title,
            session.CurrentPage.Id,
            session.CurrentPage.DisplayName,
            session.CurrentPageIndex.Value,
            session.CurrentPageIndex.DisplayNumber,
            session.ComicBook.PageCount.Value,
            session.CanGoNext,
            session.CanGoPrevious,
            session.ReadingDirection);
    }
}
