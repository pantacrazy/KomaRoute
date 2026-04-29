namespace MangaReader.Application.Models;

public sealed class ComicSource
{
    public ComicSource(ComicSourceKind kind, string location)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            throw new ArgumentException("Comic source location cannot be empty.", nameof(location));
        }

        Kind = kind;
        Location = location;
    }

    public ComicSourceKind Kind { get; }

    public string Location { get; }
}
