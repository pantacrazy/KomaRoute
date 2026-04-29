using System.IO.Compression;
using MangaReader.Application.Exceptions;
using MangaReader.Application.Models;
using MangaReader.Domain.Entities;
using MangaReader.Domain.ValueObjects;
using MangaReader.Infrastructure.PageContent;
using MangaReader.Infrastructure.Sorting;

namespace MangaReader.Infrastructure.ComicSources;

public sealed class CbzComicSourceReader
{
    public ComicBook Open(ComicSource source)
    {
        if (source.Kind != ComicSourceKind.Cbz)
        {
            throw new UnsupportedComicSourceException($"Source kind '{source.Kind}' is not supported by the CBZ reader.");
        }

        var archivePath = NormalizePath(source.Location);

        if (!File.Exists(archivePath))
        {
            throw new ComicSourceOpenException($"CBZ file does not exist: '{source.Location}'.");
        }

        if (!IsSupportedArchiveExtension(archivePath))
        {
            throw new ComicSourceOpenException($"File is not a supported CBZ/ZIP archive: '{source.Location}'.");
        }

        try
        {
            using var archive = ZipFile.OpenRead(archivePath);

            var imageEntries = archive
                .Entries
                .Where(entry => !string.IsNullOrWhiteSpace(entry.Name))
                .Where(entry => SupportedImageFormats.IsSupported(entry.Name))
                .OrderBy(entry => entry.FullName, NaturalStringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (imageEntries.Length == 0)
            {
                throw new ComicSourceOpenException($"CBZ file does not contain supported image entries: '{source.Location}'.");
            }

            var pages = imageEntries
                .Select((entry, index) => new ComicPage(
                    PageIdCodec.ForCbzPage(archivePath, entry.FullName),
                    new PageIndex(index),
                    entry.FullName))
                .ToArray();

            return new ComicBook(
                new ComicBookId($"cbz:{archivePath}"),
                Path.GetFileNameWithoutExtension(archivePath),
                pages);
        }
        catch (ComicSourceOpenException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new ComicSourceOpenException($"Unable to open CBZ file: '{source.Location}'.", exception);
        }
    }

    private static bool IsSupportedArchiveExtension(string archivePath)
    {
        var extension = Path.GetExtension(archivePath);
        return extension.Equals(".cbz", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".zip", StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizePath(string path)
    {
        return Path.GetFullPath(path);
    }
}
