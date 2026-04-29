using System.IO.Compression;
using MangaReader.Application.Abstractions;
using MangaReader.Application.Exceptions;
using MangaReader.Domain.ValueObjects;

namespace MangaReader.Infrastructure.PageContent;

public sealed class ComicPageContentProvider : IComicPageContentProvider
{
    public Task<Stream> OpenPageAsync(
        ComicBookId comicBookId,
        PageId pageId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!PageIdCodec.TryDecode(pageId, out var decoded))
        {
            throw new ComicSourceOpenException($"Page id is not recognized: '{pageId.Value}'.");
        }

        return decoded.Kind switch
        {
            InfrastructurePageSourceKind.Folder => OpenFolderPageAsync(decoded.Location, cancellationToken),
            InfrastructurePageSourceKind.Cbz => OpenCbzPageAsync(decoded.Location, decoded.EntryName, cancellationToken),
            _ => throw new ComicSourceOpenException($"Page source kind is not supported: '{decoded.Kind}'.")
        };
    }

    private static Task<Stream> OpenFolderPageAsync(string pagePath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(pagePath))
        {
            throw new ComicSourceOpenException($"Image page file does not exist: '{pagePath}'.");
        }

        try
        {
            Stream stream = File.OpenRead(pagePath);
            return Task.FromResult(stream);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ComicSourceOpenException($"Unable to open image page file: '{pagePath}'.", exception);
        }
    }

    private static Task<Stream> OpenCbzPageAsync(
        string archivePath,
        string? entryName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(entryName))
        {
            throw new ComicSourceOpenException("CBZ page id does not include an archive entry name.");
        }

        if (!File.Exists(archivePath))
        {
            throw new ComicSourceOpenException($"CBZ file does not exist: '{archivePath}'.");
        }

        try
        {
            using var archive = ZipFile.OpenRead(archivePath);
            var entry = archive.GetEntry(entryName)
                ?? throw new ComicSourceOpenException($"CBZ entry does not exist: '{entryName}'.");

            using var entryStream = entry.Open();
            Stream stream = new MemoryStream();
            entryStream.CopyTo(stream);
            stream.Position = 0;

            return Task.FromResult(stream);
        }
        catch (ComicSourceOpenException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new ComicSourceOpenException($"Unable to open CBZ page entry: '{entryName}'.", exception);
        }
    }
}
