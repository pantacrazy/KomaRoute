using MangaReader.Application.Models;
using MangaReader.Domain.Entities;

namespace MangaReader.Application.Abstractions;

public interface IComicSourceReader
{
    Task<ComicBook> OpenAsync(ComicSource source, CancellationToken cancellationToken);
}
