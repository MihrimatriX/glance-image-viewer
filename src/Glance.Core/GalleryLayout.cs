namespace Glance.Core;

/// <summary>Gallery (thumbnail grid) sizing and its opening ripple. Pure maths, so it is unit-tested and the window only applies it.</summary>
public static class GalleryLayout
{
    /// <summary>Card widths in DIPs for each zoom level of the grid, smallest first.</summary>
    public static IReadOnlyList<int> CardWidths { get; } = [120, 160, 200, 260, 340];

    public const int DefaultLevel = 2;

    /// <summary>Room under the picture for the file name.</summary>
    public const double CaptionHeight = 28;

    /// <summary>Delay between rings of the opening ripple, and the ring after which every card arrives together.</summary>
    public const double RippleStepMs = 22;
    public const int RippleMaxRings = 10;

    public static int ClampLevel(int level) => Math.Clamp(level, 0, CardWidths.Count - 1);

    /// <summary>The grid cell for a level: a 4:3 picture plus the name underneath.</summary>
    public static (double Width, double Height) CardSize(int level)
    {
        var width = CardWidths[ClampLevel(level)];
        return (width, Math.Round(width * 0.75) + CaptionHeight);
    }

    /// <summary>Thumbnail decode box in physical px: sharp at this level on this display, no bigger.</summary>
    public static int DecodeBox(int level, double dpiScale) =>
        (int)Math.Ceiling(CardWidths[ClampLevel(level)] * Math.Max(1, dpiScale));

    /// <summary>How many cards fit across <paramref name="availableWidth"/> (always at least one).</summary>
    public static int Columns(double availableWidth, double cardWidth) =>
        cardWidth <= 0 ? 1 : Math.Max(1, (int)Math.Floor(availableWidth / cardWidth));

    /// <summary>
    /// When a card starts its entrance: cards ripple out ring by ring from the current image, so the eye lands on it first.
    /// With no current image the wave starts at the top-left corner.
    /// </summary>
    public static double RippleDelayMs(int index, int current, int columns)
    {
        if (index < 0)
            return 0;
        columns = Math.Max(1, columns);
        var origin = Math.Max(0, current);
        var dr = index / columns - origin / columns;
        var dc = index % columns - origin % columns;
        var ring = Math.Sqrt(dr * dr + dc * dc);
        return Math.Min(ring, RippleMaxRings) * RippleStepMs;
    }
}
