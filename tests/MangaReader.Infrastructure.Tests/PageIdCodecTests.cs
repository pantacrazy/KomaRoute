using MangaReader.Domain.ValueObjects;
using MangaReader.Infrastructure.PageContent;
using Xunit;

namespace MangaReader.Infrastructure.Tests;

public sealed class PageIdCodecTests
{
    [Fact]
    public void TryDecode_WhenFolderPageContainsInvalidBase64_ReturnsFalse()
    {
        var decoded = PageIdCodec.TryDecode(new PageId("folder:not-valid-base64!"), out _);

        Assert.False(decoded);
    }

    [Fact]
    public void TryDecode_WhenCbzPageContainsInvalidBase64_ReturnsFalse()
    {
        var decoded = PageIdCodec.TryDecode(new PageId("cbz:not-valid-base64!:also-invalid!"), out _);

        Assert.False(decoded);
    }
}
