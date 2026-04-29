namespace MangaReader.Application.Models;

public sealed class RecentComic
{
    public RecentComic(ComicSource source, string displayName, DateTimeOffset lastOpenedAt)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Recent comic display name cannot be empty.", nameof(displayName));
        }

        Source = source;
        DisplayName = displayName;
        LastOpenedAt = lastOpenedAt;
    }

    public ComicSource Source { get; }

    public string DisplayName { get; }

    public DateTimeOffset LastOpenedAt { get; }
}
