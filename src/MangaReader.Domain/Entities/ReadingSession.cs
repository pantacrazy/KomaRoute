using MangaReader.Domain.Enums;
using MangaReader.Domain.ValueObjects;

namespace MangaReader.Domain.Entities;

public sealed class ReadingSession
{
    public ReadingSession(
        ComicBook comicBook,
        PageIndex currentPageIndex,
        ReadingDirection readingDirection = ReadingDirection.LeftToRight)
    {
        if (!currentPageIndex.IsWithin(comicBook.PageCount))
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentPageIndex),
                currentPageIndex.Value,
                "Current page index is outside the comic book range.");
        }

        ComicBook = comicBook;
        CurrentPageIndex = currentPageIndex;
        ReadingDirection = readingDirection;
    }

    public ComicBook ComicBook { get; }

    public PageIndex CurrentPageIndex { get; }

    public ReadingDirection ReadingDirection { get; }

    public ComicPage CurrentPage => ComicBook.GetPage(CurrentPageIndex);

    public bool CanGoNext => CurrentPageIndex.Value < ComicBook.PageCount.Value - 1;

    public bool CanGoPrevious => CurrentPageIndex.Value > 0;

    public ReadingSession GoNext() => GoTo(CurrentPageIndex.Next(ComicBook.PageCount));

    public ReadingSession GoPrevious() => GoTo(CurrentPageIndex.Previous());

    public ReadingSession GoTo(PageIndex pageIndex) => new(ComicBook, pageIndex, ReadingDirection);
}
