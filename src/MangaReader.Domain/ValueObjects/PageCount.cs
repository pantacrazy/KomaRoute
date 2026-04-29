namespace MangaReader.Domain.ValueObjects;

public readonly record struct PageCount
{
    public PageCount(int value)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Page count must be greater than zero.");
        }

        Value = value;
    }

    public int Value { get; }

    public override string ToString() => Value.ToString();
}
