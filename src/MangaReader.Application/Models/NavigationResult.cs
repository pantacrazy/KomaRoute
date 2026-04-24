using MangaReader.Domain.Entities;

namespace MangaReader.Application.Models;

public sealed class NavigationResult
{
    private NavigationResult(
        ReadingSession session,
        ReadingState state,
        bool pageChanged,
        bool requestedPageWasValid)
    {
        Session = session;
        State = state;
        PageChanged = pageChanged;
        RequestedPageWasValid = requestedPageWasValid;
    }

    public ReadingSession Session { get; }

    public ReadingState State { get; }

    public bool PageChanged { get; }

    public bool RequestedPageWasValid { get; }

    public static NavigationResult From(
        ReadingSession previousSession,
        ReadingSession currentSession,
        bool requestedPageWasValid = true)
    {
        return new NavigationResult(
            currentSession,
            ReadingState.FromSession(currentSession),
            previousSession.CurrentPageIndex != currentSession.CurrentPageIndex,
            requestedPageWasValid);
    }
}
