using MangaReader.Domain.Entities;
using MangaReader.Application.Models;
using MangaReader.Domain.ValueObjects;

namespace MangaReader.Application.UseCases;

public sealed class NavigatePageUseCase
{
    public NavigationResult GoNext(ReadingSession session)
    {
        var nextSession = session.CanGoNext
            ? session.GoNext()
            : session;

        return NavigationResult.From(session, nextSession);
    }

    public NavigationResult GoPrevious(ReadingSession session)
    {
        var previousSession = session.CanGoPrevious
            ? session.GoPrevious()
            : session;

        return NavigationResult.From(session, previousSession);
    }

    public NavigationResult GoTo(ReadingSession session, int zeroBasedPageIndex)
    {
        if (zeroBasedPageIndex < 0 || zeroBasedPageIndex >= session.ComicBook.PageCount.Value)
        {
            return NavigationResult.From(session, session, requestedPageWasValid: false);
        }

        return GoTo(session, new PageIndex(zeroBasedPageIndex));
    }

    public NavigationResult GoTo(ReadingSession session, PageIndex pageIndex)
    {
        if (!pageIndex.IsWithin(session.ComicBook.PageCount))
        {
            return NavigationResult.From(session, session, requestedPageWasValid: false);
        }

        return NavigationResult.From(session, session.GoTo(pageIndex));
    }
}
