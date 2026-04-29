namespace MangaReader.Domain.ValueObjects;

public readonly record struct ContinuousReadingPosition
{
    public ContinuousReadingPosition(PageIndex pageIndex, double relativeOffset)
    {
        if (double.IsNaN(relativeOffset) || double.IsInfinity(relativeOffset))
        {
            throw new ArgumentOutOfRangeException(nameof(relativeOffset), relativeOffset, "Relative offset must be a finite value.");
        }

        PageIndex = pageIndex;
        RelativeOffset = Math.Clamp(relativeOffset, 0, 1);
    }

    public PageIndex PageIndex { get; }

    public double RelativeOffset { get; }
}
