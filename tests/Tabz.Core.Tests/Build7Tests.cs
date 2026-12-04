namespace Tabz.Tests;

public class Build7Tests
{
    [Fact]
    public void Space_menu_does_not_dispose_its_owner_while_it_is_open()
    {
        Assert.True(SpaceChipMenu.AnchorToParent);
        Assert.False(SpaceChipMenu.RebuildWhileMenuOpen);
        var session = new SpaceChipMenu.Session();
        session.Show();
        session.RequestRebuild();
        Assert.True(session.MenuShown);
        Assert.False(session.DisposedDuringShow);
        Assert.Null(session.Error);
        Assert.False(session.RebuiltAfterClose);
        session.Close();
        Assert.True(session.RebuiltAfterClose);
    }

    [Fact]
    public void Imported_chrome_edge_and_firefox_files_produce_visible_board_rows()
    {
        AssertVisible(ChromeHtml(), "Gmail", "BBC");
        AssertVisible(EdgeHtml(), "Outlook", "Weather");
        AssertVisible(FirefoxHtml(), "Mozilla");
        AssertVisible(RootLinkHtml(), "Loose link");
    }

    [Fact]
    public void Startup_registration_toggles_without_touching_windows()
    {
        var store = new MemoryStartupStore();
        Assert.False(store.IsRegistered(StartupCommands.Name));
        StartupCommands.Set(store, @"C:\Tabz\Tabz.exe", true);
        Assert.True(store.IsRegistered(StartupCommands.Name));
        Assert.Equal("\"C:\\Tabz\\Tabz.exe\"", store.Command(StartupCommands.Name));
        StartupCommands.Set(store, @"C:\Tabz\Tabz.exe", false);
        Assert.False(store.IsRegistered(StartupCommands.Name));
    }

    [Fact]
    public void Minimise_to_tray_is_saved_with_the_other_settings()
    {
        using var temp = new TempLibrary();
        var settings = temp.Lib.Document.Settings.Copy();
        Assert.False(settings.MinimizeToTray);
        settings.MinimizeToTray = true;
        temp.Lib.SetSettings(settings);
        var opened = Library.Open(temp.Dir);
        Assert.True(opened.Document.Settings.MinimizeToTray);
        settings.MinimizeToTray = false;
        opened.SetSettings(settings);
        Assert.False(Library.Open(temp.Dir).Document.Settings.MinimizeToTray);
    }

    [Fact]
    public void Mode_tray_uses_the_raised_option_a_colours()
    {
        Assert.Equal("#EDEFF2", ModeChrome.LightTray);
        Assert.Equal("#E0E3E8", ModeChrome.LightTrayBorder);
        Assert.Equal("#FFFFFF", ModeChrome.LightActive);
        Assert.Equal("#A8AFBA", ModeChrome.LightActiveBorder);
        Assert.Equal("#2A2D34", ModeChrome.DarkTray);
        Assert.Equal("#383C46", ModeChrome.DarkTrayBorder);
        Assert.Equal("#3E434F", ModeChrome.DarkActive);
        Assert.Equal("#7A8496", ModeChrome.DarkActiveBorder);
        Assert.Equal(0.68f, ModeChrome.InactiveOpacity);
    }

    private static void AssertVisible(string html, params string[] titles)
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        var op = temp.Lib.ImportNetscape(html, main);
        Assert.True(op.Ok, op.Error);
        var space = temp.Lib.Document.Spaces[0];
        Assert.False(space.Folded);
        Assert.NotEmpty(space.Groups);
        Assert.All(space.Groups, group => Assert.False(group.Collapsed));
        var page = VirtualBoard.Compose(Map(space.Groups), 1280, 220, 16, 24, false, false, false, "", 32);
        Assert.Contains(page.Glyphs, glyph => glyph.Part == "group");
        foreach (var title in titles)
            Assert.Contains(page.Glyphs, glyph => glyph.Part == "link" && glyph.Text == title);
        var visible = VirtualBoard.Cull(page.Glyphs, 0, 800);
        Assert.Contains(visible, glyph => glyph.Part == "link");
    }

    private static List<VGroup> Map(List<Group> groups) => groups.Select(group =>
    {
        var copy = new VGroup { Id = group.Id, Name = group.Name, Color = group.Color, Collapsed = group.Collapsed };
        copy.Links.AddRange(group.Bookmarks.Select(Link));
        foreach (var sub in group.Subgroups)
        {
            var item = new VSub { Id = sub.Id, Name = sub.Name, Dot = sub.DotColor, Collapsed = sub.Collapsed };
            item.Links.AddRange(sub.Bookmarks.Select(Link));
            copy.Subs.Add(item);
        }
        return copy;
    }).ToList();

    private static VLink Link(Bookmark bookmark) => new()
    {
        Id = bookmark.Id,
        Title = bookmark.Title,
        Url = bookmark.Url,
        Kind = bookmark.Kind
    };

    private static string ChromeHtml() => """
        <!DOCTYPE NETSCAPE-Bookmark-file-1>
        <TITLE>Bookmarks</TITLE>
        <H1>Bookmarks</H1>
        <DL><p>
        <DT><H3 PERSONAL_TOOLBAR_FOLDER="true">Bookmarks bar</H3>
        <DL><p>
        <DT><A HREF="https://mail.google.com/">Gmail</A>
        <DT><H3>News</H3>
        <DL><p>
        <DT><A HREF="https://www.bbc.com/news">BBC</A>
        </DL><p>
        </DL><p>
        </DL><p>
        """;

    private static string EdgeHtml() => """
        <!DOCTYPE NETSCAPE-Bookmark-file-1>
        <DL><p>
        <DT><H3>Favorites bar</H3>
        <DL><p>
        <DT><A HREF="https://outlook.live.com/">Outlook</A>
        <DT><H3>Daily</H3>
        <DL><p>
        <DT><A HREF="https://weather.example/">Weather</A>
        </DL><p>
        </DL><p>
        </DL><p>
        """;

    private static string FirefoxHtml() => """
        <DL><p>
        <DT><H3>Mozilla Firefox</H3>
        <DL><p>
        <DT><A HREF="https://www.mozilla.org/">Mozilla</A>
        </DL><p>
        </DL>
        """;

    private static string RootLinkHtml() => """
        <DL><p>
        <DT><A HREF="https://example.com/loose">Loose link</A>
        </DL><p>
        """;
}
