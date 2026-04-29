namespace MangaReader.Application.Models;

public sealed class WindowPlacement
{
    public const double DefaultWidth = 1200;
    public const double DefaultHeight = 800;
    public const double MinimumWidth = 760;
    public const double MinimumHeight = 520;

    public WindowPlacement(
        double width,
        double height,
        double? positionX,
        double? positionY,
        bool isMaximized)
    {
        Width = NormalizeDimension(width, DefaultWidth, MinimumWidth);
        Height = NormalizeDimension(height, DefaultHeight, MinimumHeight);
        PositionX = NormalizePosition(positionX);
        PositionY = NormalizePosition(positionY);
        IsMaximized = isMaximized;
    }

    public double Width { get; }

    public double Height { get; }

    public double? PositionX { get; }

    public double? PositionY { get; }

    public bool IsMaximized { get; }

    public double NormalWidth => Width;

    public double NormalHeight => Height;

    public double? NormalX => PositionX;

    public double? NormalY => PositionY;

    private static double NormalizeDimension(double value, double fallback, double minimum)
    {
        return double.IsFinite(value) && value >= minimum
            ? value
            : fallback;
    }

    private static double? NormalizePosition(double? value)
    {
        return value is not null && double.IsFinite(value.Value)
            ? value
            : null;
    }
}
