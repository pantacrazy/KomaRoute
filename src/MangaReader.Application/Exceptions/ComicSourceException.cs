namespace MangaReader.Application.Exceptions;

public abstract class ComicSourceException : Exception
{
    protected ComicSourceException(string message)
        : base(message)
    {
    }

    protected ComicSourceException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
