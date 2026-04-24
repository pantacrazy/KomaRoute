using MangaReader.Application.Abstractions;
using MangaReader.Domain.Entities;

namespace MangaReader.Application.UseCases;

public sealed class GetCurrentPageContentUseCase
{
    private readonly IComicPageContentProvider comicPageContentProvider;

    public GetCurrentPageContentUseCase(IComicPageContentProvider comicPageContentProvider)
    {
        this.comicPageContentProvider = comicPageContentProvider;
    }

    public Task<Stream> ExecuteAsync(ReadingSession session, CancellationToken cancellationToken)
    {
        return comicPageContentProvider.OpenPageAsync(
            session.ComicBook.Id,
            session.CurrentPage.Id,
            cancellationToken);
    }
}
