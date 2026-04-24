using MangaReader.Domain.Entities;
using MangaReader.Domain.ValueObjects;
using MangaReader.Infrastructure.Persistence;
using Xunit;

namespace MangaReader.Infrastructure.Tests;

public sealed class JsonReadingProgressStoreTests : IDisposable
{
    private readonly string tempRoot = Path.Combine(Path.GetTempPath(), $"manga-reader-progress-tests-{Guid.NewGuid():N}");

    public JsonReadingProgressStoreTests()
    {
        Directory.CreateDirectory(tempRoot);
    }

    [Fact]
    public async Task SaveAsync_ThenGetAsync_RestoresLastPage()
    {
        var filePath = Path.Combine(tempRoot, JsonReadingProgressStore.DefaultFileName);
        var store = new JsonReadingProgressStore(filePath);
        var comicBookId = new ComicBookId("cbz:C:\\Comics\\Example.cbz");
        var updatedAt = new DateTimeOffset(2026, 4, 22, 10, 30, 0, TimeSpan.Zero);

        await store.SaveAsync(
            new ReadingProgress(comicBookId, new PageIndex(7), updatedAt),
            CancellationToken.None);

        var restored = await store.GetAsync(comicBookId, CancellationToken.None);

        Assert.NotNull(restored);
        Assert.Equal(comicBookId, restored.ComicBookId);
        Assert.Equal(7, restored.LastPageIndex.Value);
        Assert.Equal(updatedAt, restored.UpdatedAt);
    }

    [Fact]
    public async Task GetAsync_WhenFileDoesNotExist_ReturnsNull()
    {
        var store = new JsonReadingProgressStore(Path.Combine(tempRoot, "missing.json"));

        var restored = await store.GetAsync(new ComicBookId("missing"), CancellationToken.None);

        Assert.Null(restored);
    }

    [Fact]
    public async Task SaveAsync_WhenCalledConcurrently_DoesNotLoseProgressEntries()
    {
        var filePath = Path.Combine(tempRoot, JsonReadingProgressStore.DefaultFileName);
        var store = new JsonReadingProgressStore(filePath);
        var comicBookIds = Enumerable
            .Range(0, 25)
            .Select(index => new ComicBookId($"comic-{index}"))
            .ToArray();

        await Task.WhenAll(comicBookIds.Select((comicBookId, index) =>
            store.SaveAsync(
                new ReadingProgress(
                    comicBookId,
                    new PageIndex(index),
                    new DateTimeOffset(2026, 4, 22, 12, index, 0, TimeSpan.Zero)),
                CancellationToken.None)));

        foreach (var comicBookId in comicBookIds)
        {
            var restored = await store.GetAsync(comicBookId, CancellationToken.None);
            Assert.NotNull(restored);
            Assert.Equal(comicBookId, restored.ComicBookId);
        }
    }

    [Fact]
    public async Task SaveAsync_WhenDifferentStoreInstancesWriteSameFile_DoesNotLoseProgressEntries()
    {
        var filePath = Path.Combine(tempRoot, JsonReadingProgressStore.DefaultFileName);
        var comicBookIds = Enumerable
            .Range(0, 25)
            .Select(index => new ComicBookId($"multi-store-comic-{index}"))
            .ToArray();

        await Task.WhenAll(comicBookIds.Select((comicBookId, index) =>
        {
            var store = new JsonReadingProgressStore(filePath);
            return store.SaveAsync(
                new ReadingProgress(
                    comicBookId,
                    new PageIndex(index),
                    new DateTimeOffset(2026, 4, 22, 12, index, 0, TimeSpan.Zero)),
                CancellationToken.None);
        }));

        var reader = new JsonReadingProgressStore(filePath);
        foreach (var comicBookId in comicBookIds)
        {
            var restored = await reader.GetAsync(comicBookId, CancellationToken.None);
            Assert.NotNull(restored);
            Assert.Equal(comicBookId, restored.ComicBookId);
        }
    }

    [Fact]
    public async Task AtomicJsonFile_WhenWriteFails_KeepsPreviousFileAndRemovesTemporaryFile()
    {
        var filePath = Path.Combine(tempRoot, JsonReadingProgressStore.DefaultFileName);
        await File.WriteAllTextAsync(filePath, """{"stable":true}""", CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            AtomicJsonFile.WriteAsync(
                filePath,
                async (stream, token) =>
                {
                    await using var writer = new StreamWriter(
                        stream,
                        System.Text.Encoding.UTF8,
                        bufferSize: 1024,
                        leaveOpen: true);
                    await writer.WriteAsync("partial".AsMemory(), token);
                    await writer.FlushAsync(token);
                    throw new InvalidOperationException("boom");
                },
                CancellationToken.None));

        Assert.Equal("""{"stable":true}""", await File.ReadAllTextAsync(filePath, CancellationToken.None));
        Assert.Empty(Directory.GetFiles(tempRoot, "*.tmp"));
    }

    [Fact]
    public async Task GetAsync_WhenJsonHasInvalidSemanticValues_ReturnsNullForBadEntry()
    {
        var filePath = Path.Combine(tempRoot, JsonReadingProgressStore.DefaultFileName);
        await File.WriteAllTextAsync(
            filePath,
            """
            {
              "progressByComicId": {
                "bad": {
                  "comicBookId": "",
                  "lastPageIndex": -1,
                  "updatedAt": "2026-04-22T00:00:00+00:00"
                }
              }
            }
            """,
            CancellationToken.None);
        var store = new JsonReadingProgressStore(filePath);

        var restored = await store.GetAsync(new ComicBookId("bad"), CancellationToken.None);

        Assert.Null(restored);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempRoot))
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }
}
