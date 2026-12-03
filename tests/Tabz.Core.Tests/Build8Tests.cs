namespace Tabz.Tests;

public class Build8Tests
{
    [Fact]
    public void Mode_tray_paints_one_raised_pill_from_the_owner_drawn_plan()
    {
        var light = ModeTrayLayout.Compose(false, WorkMode.View, false);
        Assert.True(light.OwnerDrawn);
        Assert.Equal(ModeChrome.LightTray, light.TrayFill);
        Assert.Equal(ModeChrome.LightTrayBorder, light.TrayBorder);
        Assert.Equal(ModeChrome.LightActive, light.ActiveFill);
        Assert.Equal(ModeChrome.LightActiveBorder, light.ActiveBorder);
        Assert.Equal(ModeChrome.ShadowAlpha, light.ShadowAlpha);
        Assert.Equal(ModeChrome.ActiveBorderWidth, light.ActiveBorderWidth);
        var view = Assert.Single(light.Segments, segment => segment.Active);
        Assert.Equal("view", view.Id);
        Assert.Equal(1f, view.Opacity);
        Assert.All(light.Segments.Where(segment => !segment.Active), segment => Assert.Equal(ModeChrome.InactiveOpacity, segment.Opacity));
        var pill = Assert.Single(light.ActivePills);
        Assert.True(pill.Left >= view.Bounds.Left && pill.Right <= view.Bounds.Right);
        Assert.True(pill.Top >= view.Bounds.Top && pill.Bottom <= view.Bounds.Bottom);
        Assert.Equal("view", ModeTrayLayout.Hit(light, view.Bounds.Left + 4, view.Bounds.Top + 4));
        Assert.True(pill.Width > 8 && pill.Height > 8);

        var locked = ModeTrayLayout.Compose(false, WorkMode.Edit, true);
        Assert.Equal(2, locked.ActivePills.Count);
        Assert.True(locked.ActivePills[1].X > locked.ActivePills[0].X);
        Assert.Contains(locked.Segments, segment => segment.Id == "lock" && segment.Active && segment.Opacity == 1f);
        Assert.True(ModeTrayLayout.NeedsRepaint(WorkMode.View, false, WorkMode.Edit, false));
        Assert.True(ModeTrayLayout.NeedsRepaint(WorkMode.View, false, WorkMode.View, true));
        Assert.False(ModeTrayLayout.NeedsRepaint(WorkMode.Bulk, true, WorkMode.Bulk, true));

        var dark = ModeTrayLayout.Compose(true, WorkMode.Reorder, false);
        Assert.Equal(ModeChrome.DarkTray, dark.TrayFill);
        Assert.Equal(ModeChrome.DarkTrayBorder, dark.TrayBorder);
        Assert.Equal(ModeChrome.DarkActive, dark.ActiveFill);
        Assert.Equal(ModeChrome.DarkActiveBorder, dark.ActiveBorder);
        Assert.Equal("reorder", Assert.Single(dark.Segments, segment => segment.Active && segment.Id != "lock").Id);
    }

    [Fact]
    public void Masonry_columns_do_not_inherit_a_tall_neighbours_height()
    {
        var tall = new VGroup { Id = "tall", Name = "Tall" };
        tall.Links.AddRange(Enumerable.Range(0, 14).Select(i => new VLink { Id = "t" + i, Title = "Tall " + i, Url = "https://tall.example/" + i }));
        var side = new VGroup
        {
            Id = "side",
            Name = "Side",
            Links = [new VLink { Id = "s", Title = "Side link", Url = "https://side.example/" }]
        };
        var third = new VGroup { Id = "third", Name = "Third" };
        var page = VirtualBoard.Compose([tall, side, third], 900, 220, 16, 24, false, false, true, "", 32);
        Assert.True(page.Columns >= 2);
        var tallHeader = page.Glyphs.First(g => g.Part == "group" && g.Id == "tall");
        var sideHeader = page.Glyphs.First(g => g.Part == "group" && g.Id == "side");
        var tallBottom = page.Glyphs.Where(g => g.GroupId == "tall").Max(g => g.Bottom);
        Assert.NotEqual(tallHeader.X, sideHeader.X);
        Assert.Equal(tallHeader.Y, sideHeader.Y);
        Assert.True(sideHeader.Bottom < tallBottom - 80);
        Assert.True(page.ContentHeight < tallBottom + sideHeader.H + 200);

        var hit = VirtualBoard.Hit(page.Glyphs, sideHeader.X + 10, sideHeader.Y + 8);
        Assert.Equal("side", hit?.Id);
        var deep = page.Glyphs.Last(g => g.Part == "link" && g.GroupId == "tall");
        var deepHit = VirtualBoard.Hit(page.Glyphs, deep.X + 10, deep.Y + 4);
        Assert.Equal("tall", deepHit?.GroupId);
        Assert.NotEqual("side", deepHit?.Id);

        var visible = VirtualBoard.Cull(page.Glyphs, 0, 120);
        Assert.Contains(visible, g => g.Id == "side" && g.Part == "group");
        var deepest = page.Glyphs.Last(g => g.Part == "link" && g.GroupId == "tall");
        Assert.True(deepest.Y > 200);
        Assert.DoesNotContain(visible, g => g.Id == deepest.Id);

        var mark = VirtualBoard.DropMarker(page.Glyphs, sideHeader.X + 12, sideHeader.Y + 6);
        Assert.NotNull(mark);
        Assert.InRange(mark.Value.X, sideHeader.X, sideHeader.X + sideHeader.W);
        Assert.True(mark.Value.X >= sideHeader.X);
        Assert.True(mark.Value.X + mark.Value.W <= sideHeader.X + sideHeader.W + 1);
    }

    [Fact]
    public void Loose_browser_bookmarks_join_the_bar_instead_of_an_imported_column()
    {
        const string html = """
            <!DOCTYPE NETSCAPE-Bookmark-file-1>
            <DL><p>
            <DT><H3>Bookmarks</H3>
            <DL><p>
            <DT><A HREF="https://loose.example/">Loose</A>
            <DT><H3 PERSONAL_TOOLBAR_FOLDER="true">Bookmarks bar</H3>
            <DL><p>
            <DT><A HREF="https://bar.example/">On bar</A>
            <DT><H3>News</H3>
            <DL><p>
            <DT><A HREF="https://news.example/">BBC</A>
            </DL><p>
            </DL><p>
            </DL><p>
            <DT><A HREF="https://root.example/">Rooted</A>
            </DL>
            """;
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        var op = temp.Lib.ImportNetscape(html, main);
        Assert.True(op.Ok, op.Error);
        var names = temp.Lib.Document.Spaces[0].Groups.Select(g => g.Name).ToList();
        Assert.DoesNotContain("Imported", names);
        Assert.DoesNotContain("Bookmarks", names);
        var bar = temp.Lib.Document.Spaces[0].Groups.Single(g => g.Name == "Bookmarks bar");
        Assert.Equal(new[] { "Rooted", "Loose", "On bar" }, bar.Bookmarks.Select(b => b.Title).ToArray());
        Assert.Equal("BBC", temp.Lib.Document.Spaces[0].Groups.Single(g => g.Name == "News").Bookmarks[0].Title);
    }

    [Fact]
    public void Import_can_target_the_current_space_or_a_new_one_and_counts_only_new_bookmarks()
    {
        Assert.Equal("Chrome Import", ImportNames.Suggest(@"C:\Users\Nick\Downloads\chrome-bookmarks.html"));
        Assert.Equal("weekend", ImportNames.Suggest("weekend.html"));

        const string browser = """
            <DL><p>
            <DT><H3>Reading</H3>
            <DL><p>
            <DT><A HREF="https://read.example/">Paper</A>
            </DL><p>
            </DL>
            """;
        using var current = new TempLibrary();
        current.Lib.AddSpace("Trip");
        var trip = current.Lib.Document.Spaces.Single(s => s.Name == "Trip").Id;
        current.Lib.SetActiveSpace(trip);
        Assert.True(current.Lib.ImportNetscape(browser, trip).Ok);
        Assert.Empty(current.Lib.Document.Spaces.Single(s => s.IsMain).Groups);
        Assert.Contains(current.Lib.Document.Spaces.Single(s => s.Id == trip).Groups, g => g.Bookmarks.Any(b => b.Title == "Paper"));

        using var fresh = new TempLibrary();
        var created = fresh.Lib.ImportNetscape(browser, null, "Chrome Import");
        Assert.True(created.Ok, created.Error);
        Assert.Equal("Imported 1 bookmark", fresh.Lib.LastActionLabel);
        var landing = fresh.Lib.Document.Spaces.Single(s => s.Id == fresh.Lib.Document.ActiveSpaceId);
        Assert.Equal("Chrome Import", landing.Name);
        Assert.Empty(fresh.Lib.Document.Spaces.Single(s => s.IsMain).Groups);

        using var source = new TempLibrary();
        var sourceMain = source.Lib.Document.Spaces[0].Id;
        source.Lib.AddGroup(sourceMain, "News");
        var news = source.Lib.Document.Spaces[0].Groups[0].Id;
        source.Lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news"), news, null);
        source.Lib.AddBookmark(Sample.Web("Maps", "https://maps.example/"), news, null);
        source.Lib.AddSpace("Work");
        var work = source.Lib.Document.Spaces.Single(s => s.Name == "Work");
        source.Lib.AddGroup(work.Id, "Desk");
        source.Lib.AddBookmark(Sample.Web("Desk link", "https://desk.example/"), work.Groups[0].Id, null);
        var html = source.Lib.ExportNetscape();

        using var dest = new TempLibrary();
        var destMain = dest.Lib.Document.Spaces[0].Id;
        dest.Lib.AddGroup(destMain, "News");
        dest.Lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news"), dest.Lib.Document.Spaces[0].Groups[0].Id, null);
        dest.Lib.AddBookmark(Sample.Web("Maps", "https://maps.example/"), dest.Lib.Document.Spaces[0].Groups[0].Id, null);
        var imported = dest.Lib.ImportNetscape(html, destMain);
        Assert.True(imported.Ok, imported.Error);
        Assert.Equal("Imported 1 bookmark", dest.Lib.LastActionLabel);
        Assert.Equal("Work", dest.Lib.Document.Spaces.Single(s => s.Id == dest.Lib.Document.ActiveSpaceId).Name);
        Assert.Equal("Desk link", dest.Lib.Document.Spaces.Single(s => s.Name == "Work").Groups[0].Bookmarks[0].Title);
    }

    [Fact]
    public void Sidebar_hides_its_drop_line_while_the_board_is_dragging()
    {
        Assert.False(SidebarCue.DrawDropLine(pointerOverSidebar: true, boardDragging: true));
        Assert.False(SidebarCue.DrawDropLine(pointerOverSidebar: false, boardDragging: true));
        Assert.True(SidebarCue.DrawDropLine(pointerOverSidebar: true, boardDragging: false));
    }

    [Fact]
    public void Dropping_a_bookmark_on_a_space_moves_it_and_undoes()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News");
        var news = temp.Lib.Document.Spaces[0].Groups[0].Id;
        temp.Lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news"), news, null);
        var bookmark = temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Id;

        temp.Lib.AddSpace("Trip");
        var trip = temp.Lib.Document.Spaces.Single(s => s.Name == "Trip");
        temp.Lib.AddGroup(trip.Id, "Desk");
        var moved = temp.Lib.MoveBookmarkToSpace(bookmark, trip.Id);
        Assert.True(moved.Ok, moved.Error);
        Assert.Equal("Moved \"BBC\" to Trip", temp.Lib.LastActionLabel);
        Assert.Empty(temp.Lib.Document.Spaces[0].Groups[0].Bookmarks);
        Assert.Equal("BBC", temp.Lib.Document.Spaces.Single(s => s.Id == trip.Id).Groups[0].Bookmarks[0].Title);
        Assert.Equal("Desk", temp.Lib.Document.Spaces.Single(s => s.Id == trip.Id).Groups[0].Name);

        temp.Lib.AddSpace("Blank");
        var blank = temp.Lib.Document.Spaces.Single(s => s.Name == "Blank").Id;
        var id = temp.Lib.Document.Spaces.Single(s => s.Id == trip.Id).Groups[0].Bookmarks[0].Id;
        Assert.True(temp.Lib.MoveBookmarkToSpace(id, blank).Ok);
        var general = temp.Lib.Document.Spaces.Single(s => s.Id == blank).Groups.Single();
        Assert.Equal("General", general.Name);
        Assert.Equal("BBC", general.Bookmarks[0].Title);
        Assert.Equal("Moved \"BBC\" to Blank", temp.Lib.LastActionLabel);

        temp.Lib.Undo();
        Assert.Empty(temp.Lib.Document.Spaces.Single(s => s.Id == blank).Groups);
        Assert.Equal("BBC", temp.Lib.Document.Spaces.Single(s => s.Id == trip.Id).Groups[0].Bookmarks[0].Title);
        Assert.False(temp.Lib.MoveBookmarkToSpace(temp.Lib.Document.Spaces.Single(s => s.Id == trip.Id).Groups[0].Bookmarks[0].Id, trip.Id).Ok);
    }

    [Fact]
    public void Space_bar_uses_the_same_raised_pill_and_keeps_add_outside_the_tray()
    {
        var bar = SpaceBarLayout.Compose([("main", 36, true), ("trip", 28, false)], false, "trip");
        Assert.True(bar.Plus.Left >= bar.Tray.Right);
        Assert.All(bar.Chips, chip =>
        {
            Assert.True(chip.Bounds.Left >= bar.Tray.Left);
            Assert.True(chip.Bounds.Right <= bar.Tray.Right);
        });
        Assert.Equal(ModeChrome.LightTray, bar.TrayFill);
        Assert.Equal(ModeChrome.LightTrayBorder, bar.TrayBorder);
        Assert.Equal(ModeChrome.LightActive, bar.ActiveFill);
        Assert.Equal(ModeChrome.LightActiveBorder, bar.ActiveBorder);
        Assert.Equal(ModeChrome.ShadowAlpha, bar.ShadowAlpha);
        Assert.True(bar.Chips[0].Active);
        Assert.False(bar.Chips[1].Active);
        Assert.True(bar.Chips[1].DropTarget);
        Assert.Equal("trip", SpaceBarLayout.Hit(bar, bar.Chips[1].Bounds.Left + 4, bar.Chips[1].Bounds.Top + 4));
        var dark = SpaceBarLayout.Compose([("main", 36, true)], true, null);
        Assert.Equal(ModeChrome.DarkTray, dark.TrayFill);
        Assert.Equal(ModeChrome.DarkActive, dark.ActiveFill);
        Assert.Equal(ModeChrome.DarkActiveBorder, dark.ActiveBorder);
    }
}
