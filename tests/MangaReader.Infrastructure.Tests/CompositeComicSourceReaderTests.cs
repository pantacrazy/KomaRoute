using System.IO.Compression;
using MangaReader.Application.Exceptions;
using MangaReader.Application.Models;
using MangaReader.Infrastructure.ComicSources;
using MangaReader.Infrastructure.PageContent;
using Xunit;

namespace MangaReader.Infrastructure.Tests;

public sealed class CompositeComicSourceReaderTests : IDisposable
{
    private readonly string tempRoot = Path.Combine(Path.GetTempPath(), $"manga-reader-tests-{Guid.NewGuid():N}");

    public CompositeComicSourceReaderTests()
    {
        Directory.CreateDirectory(tempRoot);
    }

    [Fact]
    public async Task OpenAsync_WhenSourceIsFolder_EnumeratesImagesInNaturalOrder()
    {
        var folderPath = Path.Combine(tempRoot, "Folder Comic");
        Directory.CreateDirectory(folderPath);
        File.WriteAllBytes(Path.Combine(folderPath, "page10.jpg"), []);
        File.WriteAllBytes(Path.Combine(folderPath, "page2.jpg"), []);
        File.WriteAllBytes(Path.Combine(folderPath, "page1.jpg"), []);
        File.WriteAllText(Path.Combine(folderPath, "notes.txt"), "not an image");

        var reader = new CompositeComicSourceReader();

        var comicBook = await reader.OpenAsync(
            new ComicSource(ComicSourceKind.Folder, folderPath),
            CancellationToken.None);

        Assert.Equal("Folder Comic", comicBook.Title);
        Assert.Equal(new[] { "page1.jpg", "page2.jpg", "page10.jpg" }, comicBook.Pages.Select(page => page.DisplayName));
    }

    [Fact]
    public async Task OpenAsync_WhenSourceIsCbz_EnumeratesEntriesInNaturalOrder()
    {
        var cbzPath = Path.Combine(tempRoot, "comic.cbz");

        using (var archive = ZipFile.Open(cbzPath, ZipArchiveMode.Create))
        {
            archive.CreateEntry("chapter/page10.png");
            archive.CreateEntry("chapter/page2.png");
            archive.CreateEntry("chapter/page1.png");
            archive.CreateEntry("chapter/notes.txt");
        }

        var reader = new CompositeComicSourceReader();

        var comicBook = await reader.OpenAsync(
            new ComicSource(ComicSourceKind.Cbz, cbzPath),
            CancellationToken.None);

        Assert.Equal("comic", comicBook.Title);
        Assert.Equal(
            new[] { "chapter/page1.png", "chapter/page2.png", "chapter/page10.png" },
            comicBook.Pages.Select(page => page.DisplayName));
    }

    [Fact]
    public async Task OpenPageAsync_WhenSourceIsCbz_ReturnsIndependentStreamAtBeginning()
    {
        var cbzPath = Path.Combine(tempRoot, "comic.cbz");
        var expectedBytes = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10, 1, 2, 3, 4 };

        using (var archive = ZipFile.Open(cbzPath, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry("page1.png");
            await using var entryStream = entry.Open();
            await entryStream.WriteAsync(expectedBytes);
        }

        var reader = new CompositeComicSourceReader();
        var comicBook = await reader.OpenAsync(
            new ComicSource(ComicSourceKind.Cbz, cbzPath),
            CancellationToken.None);
        var contentProvider = new ComicPageContentProvider();

        await using var pageStream = await contentProvider.OpenPageAsync(
            comicBook.Id,
            comicBook.Pages[0].Id,
            CancellationToken.None);

        Assert.True(pageStream.CanSeek);
        Assert.Equal(0, pageStream.Position);

        using var buffer = new MemoryStream();
        await pageStream.CopyToAsync(buffer);
        Assert.Equal(expectedBytes, buffer.ToArray());
    }

    [Fact]
    public async Task OpenAsync_WhenFolderContainsNoImages_ThrowsComicSourceOpenException()
    {
        var folderPath = Path.Combine(tempRoot, "Empty Comic");
        Directory.CreateDirectory(folderPath);
        File.WriteAllText(Path.Combine(folderPath, "notes.txt"), "not an image");

        var reader = new CompositeComicSourceReader();

        await Assert.ThrowsAsync<ComicSourceOpenException>(() => reader.OpenAsync(
            new ComicSource(ComicSourceKind.Folder, folderPath),
            CancellationToken.None));
    }

    public void Dispose()
    {
        if (Directory.Exists(tempRoot))
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }
}
