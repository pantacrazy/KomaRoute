namespace MangaReader.Domain.ValueObjects;

public readonly record struct PageIndex : IComparable<PageIndex>
{
    public PageIndex(int value)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Page index cannot be negative.");
        }

        Value = value;
    }

    public int Value { get; }

    public int DisplayNumber => Value + 1;

    public bool IsWithin(PageCount pageCount) => Value < pageCount.Value;

    public PageIndex Next(PageCount pageCount)
    {
        if (Value >= pageCount.Value - 1)
        {
            return this;
        }

        return new PageIndex(Value + 1);
    }

    public PageIndex Previous()
    {
        if (Value == 0)
        {
            return this;
        }

        return new PageIndex(Value - 1);
    }

    public int CompareTo(PageIndex other) => Value.CompareTo(other.Value);

    public override string ToString() => Value.ToString();
}
