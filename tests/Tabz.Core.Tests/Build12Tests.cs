namespace Tabz.Tests;

public class Build12Tests
{
    [Fact]
    public void Flow_rows_use_the_same_pitch_as_a_normal_column()
    {
        var links = Enumerable.Range(0, 4).Select(i => new VLink { Id = "b" + i, Title = "Link " + i, Url = "https://example.com/" + i }).ToList();
        var column = new VGroup { Id = "col", Name = "Column", Links = links.Select(Clone).ToList() };
        var flow = new VGroup { Id = "flow", Name = "Flow", Flow = true, Links = links.Select(Clone).ToList() };
        var stacked = VirtualBoard.Compose([column], 420, 200, 16, 24, true, false, true, "", 32);
        var wrapped = VirtualBoard.Compose([flow], 520, 200, 16, 24, false, false, true, "", 32);
        var columnPitch = Pitch(stacked, "col");
        var flowPitch = Pitch(wrapped, "flow");
        Assert.Equal(columnPitch, flowPitch);
        Assert.Equal(RowMetrics.Pitch(32, RowMetrics.DefaultGap), columnPitch);

        var loose = VirtualBoard.Compose([flow], 520, 200, 16, 24, false, false, true, "", 32, rowGap: 20);
        Assert.Equal(columnPitch + (20 - RowMetrics.DefaultGap), Pitch(loose, "flow"));
        var looseColumn = VirtualBoard.Compose([column], 420, 200, 16, 24, true, false, true, "", 32, rowGap: 20);
        Assert.Equal(Pitch(loose, "flow"), Pitch(looseColumn, "col"));
    }

    [Fact]
    public void Row_spacing_is_saved_and_restore_defaults_puts_it_back()
    {
        using var temp = new TempLibrary();
        Assert.Equal(RowMetrics.DefaultGap, temp.Lib.Document.Appearance.RowGap);
        var look = temp.Lib.Document.Appearance.Copy();
        look.RowGap = 28;
        look.ColumnGap = 40;
        look.Theme = ThemeMode.Dark;
        temp.Lib.SetAppearance(look);
        var opened = Library.Open(temp.Dir);
        Assert.Equal(28, opened.Document.Appearance.RowGap);
        Assert.Equal(40, opened.Document.Appearance.ColumnGap);

        var restored = opened.Document.Appearance.Copy();
        SectionDefaults.Groups(restored);
        opened.SetAppearance(restored);
        Assert.Equal(RowMetrics.DefaultGap, opened.Document.Appearance.RowGap);
        Assert.Equal(16, opened.Document.Appearance.ColumnGap);
        Assert.Equal(ThemeMode.Dark, opened.Document.Appearance.Theme);
        Assert.Equal("Main", opened.Document.Spaces.Single(s => s.IsMain).Name);
    }

    [Theory]
    [InlineData(1f, 720)]
    [InlineData(1.25f, 860)]
    [InlineData(1.5f, 980)]
    public void Settings_cards_keep_fields_inside_and_each_section_can_reset(float scale, int scrollWidth)
    {
        foreach (var id in SettingsCards.ResetSections)
            Assert.True(SettingsCards.HasReset(id));
        Assert.False(SettingsCards.HasReset("import"));
        var card = SettingsCards.Card(scale, scrollWidth, SettingsCards.Scale(scale, SettingsCards.Margin), 220);
        var field = SettingsCards.Field(scale, card.Width, 80, 28);
        var reset = SettingsCards.ResetIcon(scale, card.Width);
        var heading = SettingsCards.Heading(scale, card.Width);
        Assert.True(field.Left >= SettingsCards.Scale(scale, SettingsCards.Padding) - 1);
        Assert.True(field.Right <= card.Width - SettingsCards.Scale(scale, SettingsCards.Padding) + 1);
        Assert.True(reset.Right <= card.Width);
        Assert.False(GroupHeaderLayout.Intersects(heading, reset));
        Assert.Equal(8, SettingsCards.Radius);
        Assert.Equal("#E3E3E3", SettingsCards.LightBorder);
        Assert.Equal("#F6F6F6", SettingsCards.FieldFill);
        Assert.Equal("#FFFFFF", SettingsCards.LightCard);
    }

    private static int Pitch(VPage page, string groupId)
    {
        var rows = page.Glyphs.Where(g => g.Part == "link" && g.GroupId == groupId).Select(g => g.Y).Distinct().OrderBy(y => y).ToList();
        Assert.True(rows.Count >= 2);
        return rows[1] - rows[0];
    }

    private static VLink Clone(VLink link) => new() { Id = link.Id, Title = link.Title, Url = link.Url };
}
