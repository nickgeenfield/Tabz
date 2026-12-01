namespace Tabz.Tests;

public class Build6Tests
{
    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    public void Empty_space_buttons_are_hit_at_common_scales(float scale)
    {
        var width = (int)Math.Round(900 * scale);
        var height = (int)Math.Round(700 * scale);
        var slots = EmptySpaceLayout.Measure(scale, width, height);
        var add = slots.Single(slot => slot.Name == "add");
        var import = slots.Single(slot => slot.Name == "import");
        Assert.Equal("add", EmptyActions.Hit(scale, width, height, add.Bounds.Left + 4, add.Bounds.Top + 4, searching: false));
        Assert.Equal("import", EmptyActions.Hit(scale, width, height, import.Bounds.Left + 4, import.Bounds.Top + 4, searching: false));
        Assert.Null(EmptyActions.Hit(scale, width, height, 2, 2, searching: false));
        Assert.Null(EmptyActions.Hit(scale, width, height, add.Bounds.Left + 4, add.Bounds.Top + 4, searching: true));
    }

    [Fact]
    public void Bookmark_drops_cross_groups_and_subgroups()
    {
        var doc = Board();
        var gmail = doc.Spaces[0].Groups[0].Bookmarks[0].Id;
        var news = doc.Spaces[0].Groups[1].Id;
        Assert.True(Arrange.MoveBookmark(doc, gmail, news, null, 0));
        Assert.Equal("Gmail", doc.Spaces[0].Groups[1].Bookmarks[0].Title);
        Assert.Empty(doc.Spaces[0].Groups[0].Bookmarks);
        var mail = doc.Spaces[0].Groups[1].Subgroups[0].Id;
        Assert.True(Arrange.MoveBookmark(doc, gmail, news, mail, 0));
        Assert.Equal("Gmail", doc.Spaces[0].Groups[1].Subgroups[0].Bookmarks[0].Title);
    }

    [Fact]
    public void Drop_resolution_finds_another_groups_column()
    {
        var page = VirtualBoard.Compose(SampleGroups(), 1200, 220, 16, 20, false, false, true, "", 32);
        var news = page.Glyphs.First(g => g.Part == "group" && g.Text == "News");
        var site = VirtualBoard.ResolveDrop(page.Glyphs, news.X + 10, news.Y + 4);
        Assert.Equal(news.Id, site.GroupId);
        var right = VirtualBoard.ResolveDrop(page.Glyphs, news.X + news.W - 4, news.Y + 4);
        Assert.True(right.GroupIndex > site.GroupIndex);
    }

    [Fact]
    public void Dragging_a_group_lands_on_the_requested_slot()
    {
        var doc = Board();
        var personal = doc.Spaces[0].Groups[0].Id;
        var news = doc.Spaces[0].Groups[1].Id;
        Assert.True(Arrange.MoveGroup(doc, personal, doc.Spaces[0].Id, 2));
        Assert.Equal(new[] { "News", "Personal" }, doc.Spaces[0].Groups.Select(g => g.Name).ToArray());
        Assert.True(Arrange.MoveGroup(doc, personal, doc.Spaces[0].Id, 0));
        Assert.Equal("Personal", doc.Spaces[0].Groups[0].Name);
        Assert.Equal(news, doc.Spaces[0].Groups[1].Id);
    }

    [Fact]
    public void New_spaces_are_plain_and_old_spaces_keep_the_global_background()
    {
        using var temp = new TempLibrary();
        var appearance = temp.Lib.Document.Appearance.Copy();
        appearance.BackgroundPreset = "sage";
        temp.Lib.SetAppearance(appearance);
        var main = temp.Lib.Document.Spaces[0];
        Assert.Null(main.OwnBackground);
        Assert.Equal("sage", SpaceLook.Effective(main, temp.Lib.Document.Appearance).BackgroundPreset);
        temp.Lib.AddSpace("Trip");
        var trip = temp.Lib.Document.Spaces.Single(s => s.Name == "Trip");
        Assert.False(trip.OwnBackground);
        Assert.Null(SpaceLook.Effective(trip, temp.Lib.Document.Appearance).BackgroundPreset);
        temp.Lib.ApplySpaceBackground(trip.Id, temp.Lib.Document.Appearance, plain: false);
        trip = temp.Lib.Document.Spaces.Single(s => s.Name == "Trip");
        Assert.True(trip.OwnBackground);
        Assert.Equal("sage", trip.BackgroundPreset);
    }

    [Fact]
    public void Chrome_and_firefox_html_imports_into_the_active_space()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        var chrome = """
            <!DOCTYPE NETSCAPE-Bookmark-file-1>
            <DL><p>
            <DT><H3>Bookmarks bar</H3>
            <DL><p>
            <DT><A HREF="https://mail.google.com/">Gmail</A>
            <DT><H3>News</H3>
            <DL><p>
            <DT><A HREF="https://www.bbc.com/">BBC</A>
            </DL><p>
            </DL><p>
            </DL>
            """;
        var op = temp.Lib.ImportNetscape(chrome, main);
        Assert.True(op.Ok);
        Assert.Contains("Imported", temp.Lib.LastActionLabel);
        Assert.Contains(temp.Lib.Document.Spaces[0].Groups, g => g.Bookmarks.Any(b => b.Title == "Gmail") || g.Subgroups.Any(s => s.Bookmarks.Any(b => b.Title == "BBC")) || g.Bookmarks.Any(b => b.Title == "BBC"));

        var firefox = """
            <DL><p>
            <DT><H3>Mozilla Firefox</H3>
            <DL><p>
            <DT><A HREF="https://www.mozilla.org/">Mozilla</A>
            </DL><p>
            </DL>
            """;
        op = temp.Lib.ImportNetscape(firefox, main);
        Assert.True(op.Ok);
        Assert.Contains(temp.Lib.Document.Spaces[0].Groups, g => g.Bookmarks.Any(b => b.Url.Contains("mozilla.org")));
    }

    [Fact]
    public void Group_colour_is_saved_on_create_and_edit()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        Assert.True(temp.Lib.AddGroup(main, "Travel", null, null, "orange").Ok);
        Assert.Equal("orange", temp.Lib.Document.Spaces[0].Groups[0].Color);
        var id = temp.Lib.Document.Spaces[0].Groups[0].Id;
        Assert.True(temp.Lib.UpdateGroup(id, "Trips", "blue").Ok);
        Assert.Equal("Trips", temp.Lib.Document.Spaces[0].Groups[0].Name);
        Assert.Equal("blue", temp.Lib.Document.Spaces[0].Groups[0].Color);
        var again = Library.Open(temp.Dir);
        Assert.Equal("blue", again.Document.Spaces[0].Groups[0].Color);
    }

    [Fact]
    public void A_copied_bookmark_can_be_pasted_into_another_group()
    {
        using var temp = new TempLibrary();
        var doc = temp.Lib.Document;
        var main = doc.Spaces[0].Id;
        temp.Lib.AddGroup(main, "Personal");
        temp.Lib.AddGroup(main, "News");
        var personal = doc.Spaces[0].Groups[0].Id;
        var news = doc.Spaces[0].Groups[1].Id;
        temp.Lib.AddBookmark(Sample.Web("Gmail", "https://mail.google.com/"), personal, null);
        BookmarkClip.Remember(doc.Spaces[0].Groups[0].Bookmarks[0]);
        var draft = BookmarkClip.PasteDraft();
        Assert.NotNull(draft);
        Assert.True(temp.Lib.PasteBookmark(news, null, draft).Ok);
        Assert.Equal("Gmail", doc.Spaces[0].Groups[1].Bookmarks[0].Title);
        Assert.NotEqual(doc.Spaces[0].Groups[0].Bookmarks[0].Id, doc.Spaces[0].Groups[1].Bookmarks[0].Id);
        temp.Lib.Undo();
        Assert.Empty(temp.Lib.Document.Spaces[0].Groups[1].Bookmarks);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    public void Move_dialog_starts_with_the_space_selector(float scale)
    {
        var width = (int)Math.Round(440 * scale);
        var slots = MoveDialogLayout.Measure(scale, width, namingGroup: true);
        Assert.False(BookmarkDialogLayout.HasOverlap(slots));
        var space = slots.Single(slot => slot.Name == "space");
        var group = slots.Single(slot => slot.Name == "group");
        Assert.True(space.Bounds.Top < 40 * scale);
        Assert.True(space.Bounds.Bottom <= group.Bounds.Top);
        Assert.Contains(slots, slot => slot.Name == "newGroup");
    }

    private static TabzDocument Board()
    {
        var gmail = Sample.Web("Gmail", "https://mail.google.com/");
        gmail.Id = "gmail";
        var personal = new Group { Id = "p", Name = "Personal", Bookmarks = new List<Bookmark> { gmail } };
        var news = new Group
        {
            Id = "n",
            Name = "News",
            Subgroups = new List<Subgroup> { new() { Id = "mail", Name = "Mail" } }
        };
        return new TabzDocument
        {
            Spaces = new List<Space> { new() { Id = "s", Name = "Main", IsMain = true, Groups = new List<Group> { personal, news } } }
        };
    }

    private static List<VGroup> SampleGroups() =>
    [
        new VGroup { Id = "p", Name = "Personal", Links = [new VLink { Id = "g", Title = "Gmail", Url = "https://mail.google.com/" }] },
        new VGroup { Id = "n", Name = "News", Links = [new VLink { Id = "b", Title = "BBC", Url = "https://bbc.com/" }] }
    ];
}
