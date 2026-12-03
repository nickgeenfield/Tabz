namespace Tabz.Tests;

public class NetscapeTests
{
    [Fact]
    public void Generic_import_turns_folders_into_groups_and_subgroups()
    {
        const string html = """
            <!DOCTYPE NETSCAPE-Bookmark-file-1>
            <META HTTP-EQUIV="Content-Type" CONTENT="text/html; charset=UTF-8">
            <TITLE>Bookmarks</TITLE>
            <H1>Bookmarks</H1>
            <DL><p>
                <DT><H3 ADD_DATE="1700000000" LAST_MODIFIED="1700000000">News</H3>
                <DL><p>
                    <DT><A HREF="https://www.bbc.com/news" ADD_DATE="1700000000" ICON="data:image/png;base64,abc">BBC</A>
                    <DT><H3>Tech</H3>
                    <DL><p>
                        <DT><A HREF="https://www.theverge.com/">The Verge</A>
                        <DT><H3>Deep</H3>
                        <DL><p>
                            <DT><A HREF="https://arstechnica.com/">Ars Technica</A>
                        </DL><p>
                    </DL><p>
                </DL><p>
                <DT><A HREF="https://example.com/?a=1&amp;b=2">AT&amp;T</A>
                <DT><A HREF="javascript:alert(1)">Skip me</A>
            </DL><p>
            """;

        using var temp = new TempLibrary();
        var result = temp.Lib.ImportNetscape(html, temp.Lib.Document.ActiveSpaceId);
        Assert.True(result.Ok);
        var main = temp.Lib.Document.Spaces.Single(s => s.IsMain);
        var news = main.Groups.Single(g => g.Name == "News");
        Assert.Equal("BBC", Assert.Single(news.Bookmarks).Title);
        Assert.Equal("https://www.bbc.com/news", news.Bookmarks[0].Url);
        var tech = news.Subgroups.Single(s => s.Name == "Tech");
        Assert.Equal("The Verge", Assert.Single(tech.Bookmarks).Title);
        var deep = news.Subgroups.Single(s => s.Name == "Tech · Deep");
        Assert.Equal("Ars Technica", Assert.Single(deep.Bookmarks).Title);
        var imported = main.Groups.Single(g => g.Name == "Bookmarks bar");
        var att = Assert.Single(imported.Bookmarks);
        Assert.Equal("AT&T", att.Title);
        Assert.Equal("https://example.com/?a=1&b=2", att.Url);
        Assert.DoesNotContain(main.Groups.SelectMany(g => g.Bookmarks.Concat(g.Subgroups.SelectMany(s => s.Bookmarks))), b => b.Title == "Skip me");
    }

    [Theory]
    [MemberData(nameof(Browsers))]
    public void Imports_netscape_exports_from_major_browsers(string browser, string html)
    {
        var parsed = NetscapeBookmarks.Parse(html);
        var titles = parsed.Spaces.SelectMany(s => s.Groups).SelectMany(g => g.Bookmarks.Concat(g.Subgroups.SelectMany(s => s.Bookmarks))).Select(b => b.Title).ToList();
        Assert.Contains("Example", titles);
        Assert.False(string.IsNullOrWhiteSpace(browser));
    }

    public static IEnumerable<object[]> Browsers()
    {
        yield return new object[]
        {
            "Chrome",
            """
            <DL><p><DT><H3>Bar</H3><DL><p><DT><A HREF="https://example.com/" ADD_DATE="10" ICON="data:image/png;base64,aa">Example</A></DL><p></DL>
            """
        };
        yield return new object[]
        {
            "Edge",
            """
            <DL><p><DT><H3>Bar</H3><DL><p><DT><A HREF="https://example.com/edge" ADD_DATE="10" ICON_URI="https://example.com/favicon.ico">Example</A></DL><p></DL>
            """
        };
        yield return new object[]
        {
            "Firefox",
            """
            <DL><p><DT><H3>Menu</H3><DL><p><DT><A HREF="https://example.com/fx" LAST_MODIFIED="10" ICON_URI="https://example.com/icon.png" TAGS="">Example</A></DL><p></DL>
            """
        };
        yield return new object[]
        {
            "Safari",
            """
            <DL><p><DT><H3>Favorites</H3><DL><p><DT><A HREF="https://example.com/safari">Example</A></DL><p></DL>
            """
        };
        yield return new object[]
        {
            "Brave",
            """
            <DL><p><DT><H3>Bookmarks</H3><DL><p><DT><A HREF="https://example.com/brave" ADD_DATE="11">Example</A></DL><p></DL>
            """
        };
        yield return new object[]
        {
            "Opera",
            """
            <DL><p><DT><H3>Opera</H3><DL><p><DT><A HREF="https://example.com/opera">Example</A></DL><p></DL>
            """
        };
    }

    [Fact]
    public void Mailto_links_import_without_tabz_attributes()
    {
        const string html = """
            <DL><p>
            <DT><H3>People</H3>
            <DL><p>
            <DT><A HREF="mailto:ada@example.com?subject=Hello%20there&amp;body=Hi%0Athere">Ada</A>
            </DL><p>
            </DL>
            """;
        using var temp = new TempLibrary();
        Assert.True(temp.Lib.ImportNetscape(html, temp.Lib.Document.ActiveSpaceId).Ok);
        var ada = temp.Lib.Document.Spaces[0].Groups.Single(g => g.Name == "People").Bookmarks.Single();
        Assert.Equal(BookmarkKind.Email, ada.Kind);
        Assert.Equal("ada@example.com", ada.EmailTo);
        Assert.Equal("Hello there", ada.EmailSubject);
        Assert.Equal("Hi\nthere", ada.EmailBody);
    }

    [Fact]
    public void Export_and_import_round_trip_spaces_groups_highlights_files_and_mail()
    {
        using var source = new TempLibrary();
        var main = source.Lib.Document.Spaces[0].Id;
        source.Lib.AddGroup(main, "News & Reading");
        var group = source.Lib.Document.Spaces[0].Groups[0];
        source.Lib.AddSubgroup(group.Id, "Wire", "rose");
        var sub = group.Subgroups[0].Id;
        source.Lib.AddBookmark(new Bookmark
        {
            Title = "BBC",
            Kind = BookmarkKind.Web,
            Url = "https://www.bbc.com/news",
            Highlight = "green",
            ShowCopyButton = true
        }, group.Id, sub);
        source.Lib.AddBookmark(new Bookmark { Title = "Notes", Kind = BookmarkKind.File, Path = @"C:\My Notes\Q3.pdf" }, group.Id, null);
        source.Lib.AddBookmark(new Bookmark { Title = "Dropbox", Kind = BookmarkKind.Folder, Path = @"D:\Dropbox\Tabz" }, group.Id, null);
        source.Lib.AddBookmark(new Bookmark
        {
            Title = "Ada",
            Kind = BookmarkKind.Email,
            EmailTo = "ada@example.com",
            EmailSubject = "Hello & goodbye",
            EmailBody = "Line 1"
        }, group.Id, sub);
        source.Lib.AddSpace("Work");
        var work = source.Lib.Document.Spaces.Single(s => s.Name == "Work").Id;
        source.Lib.AddGroup(work, "Desk");

        var html = source.Lib.ExportNetscape();
        Assert.Contains("NETSCAPE-Bookmark-file-1", html);
        Assert.Contains("TABZ_KIND=\"space\"", html);
        Assert.Contains("TABZ_KIND=\"group\"", html);
        Assert.Contains("TABZ_KIND=\"subgroup\"", html);
        Assert.Contains("TABZ_DOT=\"rose\"", html);
        Assert.Contains("TABZ_HIGHLIGHT=\"green\"", html);
        Assert.Contains("News &amp; Reading", html);

        using var dest = new TempLibrary();
        var imported = dest.Lib.ImportNetscape(html, dest.Lib.Document.ActiveSpaceId);
        Assert.True(imported.Ok);
        var mainSpace = dest.Lib.Document.Spaces.Single(s => s.IsMain);
        var news = mainSpace.Groups.Single(g => g.Name == "News & Reading");
        var wire = news.Subgroups.Single(s => s.Name == "Wire");
        Assert.Equal("rose", wire.DotColor);
        var bbc = wire.Bookmarks.Single(b => b.Title == "BBC");
        Assert.Equal("https://www.bbc.com/news", bbc.Url);
        Assert.Equal("green", bbc.Highlight);
        Assert.True(bbc.ShowCopyButton);
        var ada = wire.Bookmarks.Single(b => b.Title == "Ada");
        Assert.Equal(BookmarkKind.Email, ada.Kind);
        Assert.Equal("ada@example.com", ada.EmailTo);
        Assert.Equal("Hello & goodbye", ada.EmailSubject);
        Assert.Equal("Line 1", ada.EmailBody);
        Assert.Equal(@"C:\My Notes\Q3.pdf", news.Bookmarks.Single(b => b.Kind == BookmarkKind.File).Path);
        Assert.Equal(@"D:\Dropbox\Tabz", news.Bookmarks.Single(b => b.Kind == BookmarkKind.Folder).Path);
        Assert.Contains(dest.Lib.Document.Spaces, s => s.Name == "Work" && s.Groups.Any(g => g.Name == "Desk"));

        var again = dest.Lib.ImportNetscape(html, dest.Lib.Document.ActiveSpaceId);
        Assert.False(again.Ok);
        Assert.Equal(2, dest.Lib.Document.Spaces.Count);
        Assert.Equal(2, wire.Bookmarks.Count);
    }

    [Fact]
    public void Bookmarks_bar_folders_become_top_level_groups()
    {
        const string html = """
            <!DOCTYPE NETSCAPE-Bookmark-file-1>
            <DL><p>
                <DT><H3>Bookmarks bar</H3>
                <DL><p>
                    <DT><A HREF="https://loose.example/">Loose</A>
                    <DT><H3>Going Out</H3>
                    <DL><p>
                        <DT><A HREF="https://cafe.example/">Cafe</A>
                        <DT><H3>Dinner</H3>
                        <DL><p>
                            <DT><A HREF="https://dinner.example/">Bistro</A>
                        </DL><p>
                    </DL><p>
                </DL><p>
                <DT><H3>Other bookmarks</H3>
                <DL><p>
                    <DT><H3>Ancestry</H3>
                    <DL><p>
                        <DT><A HREF="https://ancestry.example/">Tree</A>
                    </DL><p>
                </DL><p>
                <DT><H3>Favorites bar</H3>
                <DL><p>
                    <DT><H3>Reading</H3>
                    <DL><p>
                        <DT><A HREF="https://read.example/">Paper</A>
                    </DL><p>
                </DL><p>
                <DT><H3>Projects</H3>
                <DL><p>
                    <DT><A HREF="https://proj.example/">Board</A>
                    <DT><H3>Nested</H3>
                    <DL><p>
                        <DT><A HREF="https://nested.example/">Child</A>
                    </DL><p>
                </DL><p>
            </DL><p>
            """;

        using var temp = new TempLibrary();
        Assert.True(temp.Lib.ImportNetscape(html, temp.Lib.Document.ActiveSpaceId).Ok);
        var names = temp.Lib.Document.Spaces[0].Groups.Select(g => g.Name).ToList();
        Assert.Equal(new[] { "Bookmarks bar", "Going Out", "Ancestry", "Reading", "Projects" }, names);
        var bar = temp.Lib.Document.Spaces[0].Groups[0];
        Assert.Equal("Loose", Assert.Single(bar.Bookmarks).Title);
        Assert.Empty(bar.Subgroups);
        var going = temp.Lib.Document.Spaces[0].Groups.Single(g => g.Name == "Going Out");
        Assert.Equal("Cafe", Assert.Single(going.Bookmarks).Title);
        Assert.Equal("Dinner", Assert.Single(going.Subgroups).Name);
        Assert.Equal("Bistro", going.Subgroups[0].Bookmarks[0].Title);
        var projects = temp.Lib.Document.Spaces[0].Groups.Single(g => g.Name == "Projects");
        Assert.Equal("Board", projects.Bookmarks[0].Title);
        Assert.Equal("Nested", projects.Subgroups[0].Name);
        Assert.Contains(new[] { "bookmarks bar", "Bookmarks Toolbar", "Other favorites", "Favourites bar" }, NetscapeBookmarks.IsToolbarContainer);
        Assert.False(NetscapeBookmarks.IsToolbarContainer("Going Out"));
    }

    [Fact]
    public void Empty_html_is_rejected_and_import_can_be_undone()
    {
        using var temp = new TempLibrary();
        var empty = temp.Lib.ImportNetscape("<html></html>", temp.Lib.Document.ActiveSpaceId);
        Assert.False(empty.Ok);
        Assert.Empty(temp.Lib.Document.Spaces[0].Groups);

        const string html = """
            <DL><p><DT><H3>News</H3><DL><p><DT><A HREF="https://example.com/">Example</A></DL><p></DL>
            """;
        Assert.True(temp.Lib.ImportNetscape(html, temp.Lib.Document.ActiveSpaceId).Ok);
        Assert.True(temp.Lib.CanUndo);
        temp.Lib.Undo();
        Assert.Empty(temp.Lib.Document.Spaces[0].Groups);
    }
}
