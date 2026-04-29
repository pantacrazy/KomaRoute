namespace MangaReader.Domain.ValueObjects;

public readonly record struct ComicBookId
{
    public ComicBookId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Comic book id cannot be empty.", nameof(value));
        }

        Value = value;
    }

    public string Value { get; }

    public override string ToString() => Value;
}
