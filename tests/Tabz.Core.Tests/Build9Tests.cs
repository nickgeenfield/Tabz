namespace Tabz.Tests;

public class Build9Tests
{
    [Fact]
    public void Dragging_a_group_onto_another_space_keeps_its_contents_and_undoes()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News", null, null, "rose");
        var news = temp.Lib.Document.Spaces[0].Groups[0];
        temp.Lib.AddSubgroup(news.Id, "Wire", "blue");
        temp.Lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news"), news.Id, null);
        temp.Lib.AddBookmark(Sample.Web("Maps", "https://maps.example/"), news.Id, news.Subgroups[0].Id);
        var groupId = news.Id;

        temp.Lib.AddSpace("Trip");
        var trip = temp.Lib.Document.Spaces.Single(s => s.Name == "Trip").Id;
        var moved = temp.Lib.MoveGroupToSpace(groupId, trip, int.MaxValue);
        Assert.True(moved.Ok, moved.Error);
        Assert.Equal("Moved group \"News\" to Trip", temp.Lib.LastActionLabel);
        Assert.Empty(temp.Lib.Document.Spaces[0].Groups);
        var landed = temp.Lib.Document.Spaces.Single(s => s.Id == trip).Groups.Single();
        Assert.Equal(groupId, landed.Id);
        Assert.Equal("rose", landed.Color);
        Assert.Equal("BBC", landed.Bookmarks[0].Title);
        Assert.Equal("Wire", landed.Subgroups[0].Name);
        Assert.Equal("blue", landed.Subgroups[0].DotColor);
        Assert.Equal("Maps", landed.Subgroups[0].Bookmarks[0].Title);

        temp.Lib.Undo();
        Assert.Empty(temp.Lib.Document.Spaces.Single(s => s.Id == trip).Groups);
        var restored = temp.Lib.Document.Spaces[0].Groups.Single();
        Assert.Equal("News", restored.Name);
        Assert.Equal("BBC", restored.Bookmarks[0].Title);
        Assert.Equal("Maps", restored.Subgroups[0].Bookmarks[0].Title);
    }

    [Fact]
    public void Glyph_mode_skips_favicons_and_favicon_mode_asks_for_them()
    {
        Assert.False(BookmarkIcons.DrawFavicon(IconMode.Glyphs));
        Assert.False(BookmarkIcons.FetchFavicon(IconMode.Glyphs, BookmarkKind.Web));
        Assert.False(BookmarkIcons.FetchFavicon(IconMode.Glyphs, BookmarkKind.File));
        Assert.True(BookmarkIcons.DrawFavicon(IconMode.Favicons));
        Assert.True(BookmarkIcons.FetchFavicon(IconMode.Favicons, BookmarkKind.Web));
        Assert.False(BookmarkIcons.FetchFavicon(IconMode.Favicons, BookmarkKind.Email));
        Assert.Equal("web", BookmarkIcons.Glyph(BookmarkKind.Web));
        Assert.Equal("file", BookmarkIcons.Glyph(BookmarkKind.File));
        Assert.Equal("folder", BookmarkIcons.Glyph(BookmarkKind.Folder));
        Assert.Equal("email", BookmarkIcons.Glyph(BookmarkKind.Email));

        using var temp = new TempLibrary();
        var appearance = temp.Lib.Document.Appearance.Copy();
        appearance.Icons = IconMode.Glyphs;
        temp.Lib.SetAppearance(appearance);
        var opened = Library.Open(temp.Dir);
        Assert.Equal(IconMode.Glyphs, opened.Document.Appearance.Icons);
        Assert.False(BookmarkIcons.DrawFavicon(opened.Document.Appearance.Icons));
        appearance.Icons = IconMode.Favicons;
        opened.SetAppearance(appearance);
        Assert.Equal(IconMode.Favicons, Library.Open(temp.Dir).Document.Appearance.Icons);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    public void Chevron_and_colour_dot_never_overlap(float scale)
    {
        foreach (var color in new[] { "", "neutral", "none", "blue", "rose" })
        {
            var show = GroupHeaderLayout.ShowsDot(color);
            var marks = GroupHeaderLayout.Measure(scale, 12, 4, 240, 34, show);
            Assert.False(GroupHeaderLayout.Intersects(marks.Chevron, marks.Dot));
            Assert.True(marks.Title.Left >= marks.Chevron.Right);
            Assert.False(GroupHeaderLayout.Intersects(marks.Chevron, marks.Title));
            if (show)
            {
                Assert.True(marks.Dot.Left >= marks.Chevron.Right + (int)Math.Round(6 * scale) - 1);
                Assert.True(marks.Title.Left >= marks.Dot.Right + (int)Math.Round(6 * scale) - 1);
                Assert.False(GroupHeaderLayout.Intersects(marks.Dot, marks.Title));
                Assert.InRange(marks.Dot.Width, 8, (int)Math.Round(9 * scale) + 1);
            }
            else Assert.Equal(0, marks.Dot.Width);
        }
    }

    [Theory]
    [InlineData(1f, 1040, 740)]
    [InlineData(1.25f, 1100, 780)]
    [InlineData(1.5f, 1200, 860)]
    public void About_card_stays_clear_of_the_close_button(float scale, int width, int height)
    {
        var plan = AboutPlacement.Measure(scale, width, height);
        Assert.False(GroupHeaderLayout.Intersects(plan.Card, plan.Close));
        Assert.True(plan.Card.Left >= plan.Scroll.Right);
        Assert.True(plan.Card.Right <= width);
        Assert.True(plan.Close.Right <= plan.Scroll.Right);
        Assert.True(plan.Close.Bottom <= height);
        Assert.Equal("Tabz", AboutCopy.Name);
        Assert.Equal("Portable desktop bookmark launchpad for Windows.", AboutCopy.Summary);
        Assert.Equal("© 2026 N E Greenfield", AboutCopy.Copyright);
        Assert.Equal("Version 1.5", AboutCopy.VersionLine);
        Assert.Equal("1.5", AboutCopy.InformationalVersion);
        Assert.Equal("1.5.0.0", AboutCopy.AssemblyVersion);
    }
}
