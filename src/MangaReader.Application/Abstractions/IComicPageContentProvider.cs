using MangaReader.Domain.ValueObjects;

namespace MangaReader.Application.Abstractions;

public interface IComicPageContentProvider
{
    Task<Stream> OpenPageAsync(
        ComicBookId comicBookId,
        PageId pageId,
        CancellationToken cancellationToken);
}
