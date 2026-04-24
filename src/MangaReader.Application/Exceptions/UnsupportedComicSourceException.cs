namespace MangaReader.Application.Exceptions;

public sealed class UnsupportedComicSourceException : ComicSourceException
{
    public UnsupportedComicSourceException(string message)
        : base(message)
    {
    }
}
