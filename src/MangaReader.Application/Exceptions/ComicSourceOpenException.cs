namespace MangaReader.Application.Exceptions;

public sealed class ComicSourceOpenException : ComicSourceException
{
    public ComicSourceOpenException(string message)
        : base(message)
    {
    }

    public ComicSourceOpenException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
