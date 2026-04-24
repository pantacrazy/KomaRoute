namespace MangaReader.Infrastructure.ComicSources;

internal static class SupportedImageFormats
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp",
        ".bmp",
        ".gif"
    };

    public static bool IsSupported(string fileName)
    {
        return Extensions.Contains(Path.GetExtension(fileName));
    }
}
