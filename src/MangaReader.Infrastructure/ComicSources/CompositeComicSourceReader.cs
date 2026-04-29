using MangaReader.Application.Abstractions;
using MangaReader.Application.Exceptions;
using MangaReader.Application.Models;
using MangaReader.Domain.Entities;

namespace MangaReader.Infrastructure.ComicSources;

public sealed class CompositeComicSourceReader : IComicSourceReader
{
    private readonly FolderComicSourceReader folderReader;
    private readonly CbzComicSourceReader cbzReader;

    public CompositeComicSourceReader()
        : this(new FolderComicSourceReader(), new CbzComicSourceReader())
    {
    }

    public CompositeComicSourceReader(
        FolderComicSourceReader folderReader,
        CbzComicSourceReader cbzReader)
    {
        this.folderReader = folderReader;
        this.cbzReader = cbzReader;
    }

    public Task<ComicBook> OpenAsync(ComicSource source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var comicBook = source.Kind switch
        {
            ComicSourceKind.Folder => folderReader.Open(source),
            ComicSourceKind.Cbz => cbzReader.Open(source),
            _ => throw new UnsupportedComicSourceException($"Unsupported comic source kind: '{source.Kind}'.")
        };

        return Task.FromResult(comicBook);
    }
}
