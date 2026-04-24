using MangaReader.Application.Exceptions;
using MangaReader.Application.Models;
using MangaReader.Domain.Entities;
using MangaReader.Domain.ValueObjects;
using MangaReader.Infrastructure.PageContent;
using MangaReader.Infrastructure.Sorting;

namespace MangaReader.Infrastructure.ComicSources;

public sealed class FolderComicSourceReader
{
    public ComicBook Open(ComicSource source)
    {
        if (source.Kind != ComicSourceKind.Folder)
        {
            throw new UnsupportedComicSourceException($"Source kind '{source.Kind}' is not supported by the folder reader.");
        }

        var folderPath = NormalizePath(source.Location);

        if (!Directory.Exists(folderPath))
        {
            throw new ComicSourceOpenException($"Comic folder does not exist: '{source.Location}'.");
        }

        try
        {
            var imagePaths = Directory
                .GetFiles(folderPath)
                .Where(SupportedImageFormats.IsSupported)
                .OrderBy(Path.GetFileName, NaturalStringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (imagePaths.Length == 0)
            {
                throw new ComicSourceOpenException($"Comic folder does not contain supported image files: '{source.Location}'.");
            }

            var pages = imagePaths
                .Select((path, index) => new ComicPage(
                    PageIdCodec.ForFolderPage(path),
                    new PageIndex(index),
                    Path.GetFileName(path)))
                .ToArray();

            return new ComicBook(
                new ComicBookId($"folder:{folderPath}"),
                new DirectoryInfo(folderPath).Name,
                pages);
        }
        catch (ComicSourceOpenException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ComicSourceOpenException($"Unable to open comic folder: '{source.Location}'.", exception);
        }
    }

    private static string NormalizePath(string path)
    {
        return Path
            .GetFullPath(path)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }
}
