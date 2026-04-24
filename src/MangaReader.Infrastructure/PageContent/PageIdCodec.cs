using System.Text;
using MangaReader.Domain.ValueObjects;

namespace MangaReader.Infrastructure.PageContent;

internal enum InfrastructurePageSourceKind
{
    Folder,
    Cbz
}

internal sealed record DecodedPageId(
    InfrastructurePageSourceKind Kind,
    string Location,
    string? EntryName);

internal static class PageIdCodec
{
    private const char Separator = ':';

    public static PageId ForFolderPage(string pagePath)
    {
        return new PageId($"folder{Separator}{Encode(pagePath)}");
    }

    public static PageId ForCbzPage(string archivePath, string entryName)
    {
        return new PageId($"cbz{Separator}{Encode(archivePath)}{Separator}{Encode(entryName)}");
    }

    public static bool TryDecode(PageId pageId, out DecodedPageId decoded)
    {
        try
        {
            var parts = pageId.Value.Split(Separator);

            if (parts is ["folder", var encodedPath])
            {
                decoded = new DecodedPageId(
                    InfrastructurePageSourceKind.Folder,
                    Decode(encodedPath),
                    EntryName: null);

                return true;
            }

            if (parts is ["cbz", var encodedArchivePath, var encodedEntryName])
            {
                decoded = new DecodedPageId(
                    InfrastructurePageSourceKind.Cbz,
                    Decode(encodedArchivePath),
                    Decode(encodedEntryName));

                return true;
            }
        }
        catch (FormatException)
        {
        }

        decoded = new DecodedPageId(InfrastructurePageSourceKind.Folder, string.Empty, EntryName: null);
        return false;
    }

    private static string Encode(string value)
    {
        return Convert
            .ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string Decode(string value)
    {
        var base64 = value
            .Replace('-', '+')
            .Replace('_', '/');

        var padding = base64.Length % 4;
        if (padding > 0)
        {
            base64 = base64.PadRight(base64.Length + 4 - padding, '=');
        }

        return Encoding.UTF8.GetString(Convert.FromBase64String(base64));
    }
}
