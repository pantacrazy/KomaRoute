using MangaReader.Domain.ValueObjects;

namespace MangaReader.Domain.Entities;

public sealed class ComicBook
{
    public ComicBook(ComicBookId id, string title, IEnumerable<ComicPage> pages)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Comic book title cannot be empty.", nameof(title));
        }

        var orderedPages = pages
            .OrderBy(page => page.Index.Value)
            .ToArray();

        if (orderedPages.Length == 0)
        {
            throw new ArgumentException("A comic book must contain at least one page.", nameof(pages));
        }

        EnsurePageIndexesAreContiguous(orderedPages);

        Id = id;
        Title = title;
        Pages = orderedPages;
        PageCount = new PageCount(orderedPages.Length);
    }

    public ComicBookId Id { get; }

    public string Title { get; }

    public IReadOnlyList<ComicPage> Pages { get; }

    public PageCount PageCount { get; }

    public ComicPage GetPage(PageIndex index)
    {
        if (!index.IsWithin(PageCount))
        {
            throw new ArgumentOutOfRangeException(nameof(index), index.Value, "Page index is outside the comic book range.");
        }

        return Pages[index.Value];
    }

    private static void EnsurePageIndexesAreContiguous(IReadOnlyList<ComicPage> pages)
    {
        for (var expectedIndex = 0; expectedIndex < pages.Count; expectedIndex++)
        {
            if (pages[expectedIndex].Index.Value != expectedIndex)
            {
                throw new ArgumentException("Comic page indexes must be zero-based and contiguous.", nameof(pages));
            }
        }
    }
}
