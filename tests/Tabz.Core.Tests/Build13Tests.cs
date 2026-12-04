namespace Tabz.Tests;

public class Build13Tests
{
    [Fact]
    public void Reset_icon_is_an_open_circular_arrow_with_a_separate_head()
    {
        foreach (var size in new[] { 16f, 20f, 32f, 48f, 64f })
        {
            var mark = ResetArrow.Measure(size);
            Assert.Equal(270f, mark.Sweep);
            Assert.True(ResetArrow.GapFacesTopRight);
            var start = Angle(mark, mark.StartAngle);
            var tip = Distance(mark.CenterX, mark.CenterY, mark.TipX, mark.TipY);
            Assert.InRange(tip, mark.Radius * 0.9f, mark.Radius * 1.1f);
            var opening = Distance(mark.TipX, mark.TipY, start.X, start.Y);
            Assert.True(opening > mark.Radius * 0.9f);
            var wingSpan = Distance(mark.WingAX, mark.WingAY, mark.WingBX, mark.WingBY);
            Assert.True(wingSpan > size * 0.12f);
            Assert.True(Distance(mark.TipX, mark.TipY, mark.WingAX, mark.WingAY) < opening * 0.6f);
        }
    }

    [Fact]
    public void Settings_wheel_scrolls_the_panel_and_does_not_change_a_control()
    {
        var open = SettingsWheel.Decide(settingsIsOpen: true);
        Assert.True(open.ScrollPanel);
        Assert.False(open.ChangeControl);
        var closed = SettingsWheel.Decide(settingsIsOpen: false);
        Assert.False(closed.ScrollPanel);
        Assert.False(closed.ChangeControl);
        Assert.Equal(120, SettingsWheel.Delta(120L << 16));
        Assert.Equal(-120, SettingsWheel.Delta((-120L) << 16));
        Assert.Equal(80, SettingsWheel.NextOffset(200, 120, 1000));
        Assert.Equal(0, SettingsWheel.NextOffset(40, 120, 1000));
        Assert.Equal(1000, SettingsWheel.NextOffset(900, -120, 1000));
    }

    private static (float X, float Y) Angle(ResetArrowMark mark, float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return (mark.CenterX + mark.Radius * MathF.Cos(radians), mark.CenterY + mark.Radius * MathF.Sin(radians));
    }

    private static float Distance(float x1, float y1, float x2, float y2)
    {
        var dx = x1 - x2;
        var dy = y1 - y2;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
