using MangaReader.Domain.ValueObjects;

namespace MangaReader.Domain.Entities;

public sealed class ComicPage
{
    public ComicPage(PageId id, PageIndex index, string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Page display name cannot be empty.", nameof(displayName));
        }

        Id = id;
        Index = index;
        DisplayName = displayName;
    }

    public PageId Id { get; }

    public PageIndex Index { get; }

    public string DisplayName { get; }
}
