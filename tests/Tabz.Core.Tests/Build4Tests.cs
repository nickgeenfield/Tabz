namespace Tabz.Tests;

public class Build4Tests
{
    [Fact]
    public void Safe_focus_rejects_missing_hidden_and_disabled_controls()
    {
        Assert.False(FocusGuard.CanActivate(false, true, true, true));
        Assert.False(FocusGuard.CanActivate(true, false, true, true));
        Assert.False(FocusGuard.CanActivate(true, true, false, true));
        Assert.False(FocusGuard.CanActivate(true, true, true, false));
        Assert.True(FocusGuard.CanActivate(true, true, true, true));
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(1600)]
    [InlineData(1920)]
    public void Wide_boards_place_groups_in_more_than_one_column(int viewport)
    {
        var slots = Masonry.Place(6, viewport, 208, 16, 28);
        Assert.Equal(6, slots.Count);
        Assert.True(slots.Select(slot => slot.X).Distinct().Count() >= 3);
        Assert.NotEqual(slots[0].X, slots[1].X);
        Assert.Equal(28, slots[0].X);
        Assert.All(slots, slot => Assert.True(slot.X >= 28));
    }

    [Fact]
    public void A_narrow_board_may_use_a_single_column()
    {
        var slots = Masonry.Place(4, 320, 208, 16, 28);
        Assert.All(slots, slot => Assert.Equal(slots[0].X, slot.X));
    }

    [Fact]
    public void Scroll_extent_includes_bottom_padding_and_wheel_deltas_stay_in_range()
    {
        var extent = ScrollMath.Extent(2400);
        Assert.Equal(2480, extent);
        var max = ScrollMath.Max(extent, 800);
        Assert.True(max > 0);
        Assert.Equal(0, ScrollMath.Move(0, 120, max));
        Assert.Equal(max, ScrollMath.Move(max, -5000, max));
        Assert.Equal(220, ScrollMath.Move(100, -120, max));
        Assert.InRange(ScrollMath.Move(400, 250, max), 0, max);
        Assert.Equal(0, ScrollMath.Max(100, 800));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    public void Bookmark_dialog_rows_do_not_overlap_at_common_dpi_scales(float scale)
    {
        var width = (int)Math.Round(520 * scale);
        foreach (var field in new[] { DialogField.Website, DialogField.File, DialogField.Email })
        {
            var slots = BookmarkDialogLayout.Measure(scale, width, field);
            Assert.NotEmpty(slots);
            Assert.All(slots, slot =>
            {
                Assert.True(slot.Bounds.Width > 0);
                Assert.True(slot.Bounds.Height > 0);
                Assert.True(slot.Bounds.Left >= 0);
                Assert.True(slot.Bounds.Right <= width + 1);
            });
            Assert.False(BookmarkDialogLayout.HasOverlap(slots));
            var address = slots.Single(slot => slot.Name == "address");
            var title = slots.Single(slot => slot.Name == "title");
            var addressLabel = slots.Single(slot => slot.Name == "addressLabel");
            Assert.True(addressLabel.Bounds.Top < address.Bounds.Top);
            Assert.True(address.Bounds.Bottom <= title.Bounds.Top);
            Assert.True(address.Bounds.Width > 100 * scale);
            if (field == DialogField.File)
            {
                var browse = slots.Single(slot => slot.Name == "browse");
                Assert.True(browse.Bounds.Left >= address.Bounds.Right - 1);
            }
        }
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    public void Empty_space_text_does_not_overlap_its_buttons(float scale)
    {
        var width = (int)Math.Round(1100 * scale);
        var height = (int)Math.Round(700 * scale);
        var slots = EmptySpaceLayout.Measure(scale, width, height);
        Assert.False(EmptySpaceLayout.HasOverlap(slots));
        Assert.All(slots, slot =>
        {
            Assert.True(slot.Bounds.Width > 0);
            Assert.True(slot.Bounds.Height > 0);
            Assert.True(slot.Bounds.Left >= 0);
            Assert.True(slot.Bounds.Right <= width);
            Assert.True(slot.Bounds.Bottom <= height);
        });
        var heading = slots.Single(slot => slot.Name == "heading");
        var add = slots.Single(slot => slot.Name == "add");
        Assert.True(heading.Bounds.Bottom < add.Bounds.Top);
        Assert.True(heading.Bounds.Width >= 200 * scale);
    }

    [Fact]
    public void Toasts_hide_after_four_seconds_or_when_clicked()
    {
        Assert.Equal(TimeSpan.FromSeconds(4), ToastTiming.Lifetime);
        Assert.False(ToastTiming.ShouldHide(TimeSpan.FromSeconds(3.9), clicked: false));
        Assert.True(ToastTiming.ShouldHide(TimeSpan.FromSeconds(4), clicked: false));
        Assert.True(ToastTiming.ShouldHide(TimeSpan.Zero, clicked: true));
    }

    [Fact]
    public void Search_hint_keeps_room_for_the_full_shortcut()
    {
        var hintWidth = 58;
        var width = SearchChrome.BoxWidth(hintWidth, iconWidth: 16, padding: 10);
        Assert.True(SearchChrome.HintFits(width, hintWidth, 16, 10));
        Assert.False(SearchChrome.HintFits(70, hintWidth, 16, 10));
    }
}
