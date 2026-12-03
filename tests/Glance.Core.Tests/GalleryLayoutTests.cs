using Glance.Core;

namespace Glance.Core.Tests;

public class GalleryLayoutTests
{
    [Fact]
    public void Levels_grow_and_clamp()
    {
        for (var level = 1; level < GalleryLayout.CardWidths.Count; level++)
            Assert.True(GalleryLayout.CardSize(level).Width > GalleryLayout.CardSize(level - 1).Width);
        Assert.Equal(GalleryLayout.CardSize(0), GalleryLayout.CardSize(-5));
        Assert.Equal(GalleryLayout.CardSize(GalleryLayout.CardWidths.Count - 1), GalleryLayout.CardSize(99));
    }

    [Fact]
    public void Card_is_a_four_by_three_picture_plus_caption()
    {
        var (width, height) = GalleryLayout.CardSize(GalleryLayout.DefaultLevel);
        Assert.Equal(width * 0.75 + GalleryLayout.CaptionHeight, height);
    }

    [Fact]
    public void Decode_box_follows_display_scale_but_never_shrinks_below_one()
    {
        Assert.Equal(400, GalleryLayout.DecodeBox(GalleryLayout.DefaultLevel, 2));
        Assert.Equal(200, GalleryLayout.DecodeBox(GalleryLayout.DefaultLevel, 0.5));
    }

    [Theory]
    [InlineData(1000.0, 200.0, 5)]
    [InlineData(999.0, 200.0, 4)]
    [InlineData(50.0, 200.0, 1)]
    [InlineData(100.0, 0.0, 1)]
    public void Columns_fit_the_width(double width, double card, int expected) =>
        Assert.Equal(expected, GalleryLayout.Columns(width, card));

    [Fact]
    public void Ripple_starts_at_the_current_card_and_spreads_out()
    {
        const int columns = 5, current = 12;   // row 2, column 2
        Assert.Equal(0.0, GalleryLayout.RippleDelayMs(current, current, columns));
        var neighbour = GalleryLayout.RippleDelayMs(current + 1, current, columns);
        var further = GalleryLayout.RippleDelayMs(current + 2, current, columns);
        Assert.True(neighbour > 0);
        Assert.True(further > neighbour);
        // Symmetric: the card above is as near as the card beside.
        Assert.Equal(neighbour, GalleryLayout.RippleDelayMs(current - columns, current, columns), 6);
    }

    [Fact]
    public void Ripple_is_capped_so_far_cards_do_not_lag()
    {
        var far = GalleryLayout.RippleDelayMs(10_000, 0, 4);
        Assert.Equal(GalleryLayout.RippleMaxRings * GalleryLayout.RippleStepMs, far);
    }

    [Fact]
    public void Ripple_without_current_image_starts_top_left()
    {
        Assert.Equal(0.0, GalleryLayout.RippleDelayMs(0, -1, 4));
        Assert.True(GalleryLayout.RippleDelayMs(5, -1, 4) > 0);
    }
}
