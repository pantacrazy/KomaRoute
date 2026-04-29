namespace MangaReader.Infrastructure.Sorting;

internal sealed class NaturalStringComparer : IComparer<string?>
{
    public static NaturalStringComparer OrdinalIgnoreCase { get; } = new();

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        var xIndex = 0;
        var yIndex = 0;

        while (xIndex < x.Length && yIndex < y.Length)
        {
            var xChar = x[xIndex];
            var yChar = y[yIndex];

            if (char.IsDigit(xChar) && char.IsDigit(yChar))
            {
                var numberCompare = CompareNumberRuns(x, ref xIndex, y, ref yIndex);
                if (numberCompare != 0)
                {
                    return numberCompare;
                }

                continue;
            }

            var charCompare = char.ToUpperInvariant(xChar).CompareTo(char.ToUpperInvariant(yChar));
            if (charCompare != 0)
            {
                return charCompare;
            }

            xIndex++;
            yIndex++;
        }

        return x.Length.CompareTo(y.Length);
    }

    private static int CompareNumberRuns(string x, ref int xIndex, string y, ref int yIndex)
    {
        var xStart = xIndex;
        var yStart = yIndex;

        while (xIndex < x.Length && char.IsDigit(x[xIndex]))
        {
            xIndex++;
        }

        while (yIndex < y.Length && char.IsDigit(y[yIndex]))
        {
            yIndex++;
        }

        var xSignificantStart = SkipLeadingZeroes(x, xStart, xIndex);
        var ySignificantStart = SkipLeadingZeroes(y, yStart, yIndex);

        var xSignificantLength = xIndex - xSignificantStart;
        var ySignificantLength = yIndex - ySignificantStart;

        if (xSignificantLength != ySignificantLength)
        {
            return xSignificantLength.CompareTo(ySignificantLength);
        }

        for (var offset = 0; offset < xSignificantLength; offset++)
        {
            var digitCompare = x[xSignificantStart + offset].CompareTo(y[ySignificantStart + offset]);
            if (digitCompare != 0)
            {
                return digitCompare;
            }
        }

        return (xIndex - xStart).CompareTo(yIndex - yStart);
    }

    private static int SkipLeadingZeroes(string value, int start, int end)
    {
        var index = start;

        while (index < end - 1 && value[index] == '0')
        {
            index++;
        }

        return index;
    }
}
