namespace Tabz.Tests;

public class SearchAndEditTests
{
    [Fact]
    public void CtrlK_search_filters_titles_urls_paths_domains_and_spaces()
    {
        using var temp = new TempLibrary();
        var lib = temp.Lib;
        var main = lib.Document.Spaces[0].Id;
        lib.AddGroup(main, "News");
        var news = lib.Document.Spaces[0].Groups[0].Id;
        lib.AddSubgroup(news, "Wire", "amber");
        var wire = lib.Document.Spaces[0].Groups[0].Subgroups[0].Id;
        lib.AddBookmark(Sample.Web("BBC News", "https://www.bbc.co.uk/sport"), news, wire);
        lib.AddBookmark(new Bookmark { Title = "Quarterly", Kind = BookmarkKind.File, Path = @"C:\Reports\Q3.pdf" }, news, null);
        lib.AddBookmark(new Bookmark
        {
            Title = "Ada",
            Kind = BookmarkKind.Email,
            EmailTo = "ada@example.com",
            EmailSubject = "Invoice 12"
        }, news, null);
        lib.AddSpace("Work");
        var work = lib.Document.Spaces.Single(s => s.Name == "Work");
        lib.AddGroup(work.Id, "Desk");
        lib.AddBookmark(Sample.Web("Work BBC", "https://www.bbc.com/news"), work.Groups[0].Id, null);
        lib.SetActiveSpace(main);

        Assert.Empty(SearchService.Search(lib.Document, "   ", main, false));
        var title = SearchService.Search(lib.Document, "bbc news", main, false);
        Assert.Equal("BBC News", Assert.Single(title).Title);
        var domain = SearchService.Search(lib.Document, "bbc.co.uk", main, false);
        Assert.Equal("BBC News", Assert.Single(domain).Title);
        var path = SearchService.Search(lib.Document, "q3.pdf", main, false);
        Assert.Equal("Quarterly", Assert.Single(path).Title);
        var mail = SearchService.Search(lib.Document, "invoice", main, false);
        Assert.Equal("Ada", Assert.Single(mail).Title);
        Assert.Empty(SearchService.Search(lib.Document, "https", main, true));

        var activeOnly = SearchService.Search(lib.Document, "bbc", main, false);
        Assert.DoesNotContain(activeOnly, h => h.Title == "Work BBC");
        var everywhere = SearchService.Search(lib.Document, "bbc", main, true);
        Assert.Equal(new[] { "BBC News", "Work BBC" }, everywhere.Select(h => h.Title).ToArray());
        Assert.Equal("sport", SearchService.Search(lib.Document, "sport", main, false).Single().Title == "BBC News" ? "sport" : "");
    }

    [Fact]
    public void Bulk_highlight_move_and_delete_are_undoable()
    {
        using var temp = new TempLibrary();
        var lib = temp.Lib;
        var main = lib.Document.Spaces[0].Id;
        lib.AddGroup(main, "News");
        lib.AddGroup(main, "Later");
        var news = lib.Document.Spaces[0].Groups[0];
        var later = lib.Document.Spaces[0].Groups[1];
        lib.AddSubgroup(news.Id, "Wire", "blue");
        var wire = news.Subgroups[0];
        lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news"), news.Id, wire.Id);
        lib.AddBookmark(Sample.Web("AP", "https://apnews.com"), news.Id, null);
        lib.AddBookmark(Sample.Web("CNN", "https://www.cnn.com"), news.Id, null);
        var ids = news.Bookmarks.Concat(wire.Bookmarks).Select(b => b.Id).ToList();
        var bbc = wire.Bookmarks[0].Id;
        var ap = news.Bookmarks[0].Id;

        lib.BulkHighlight(new[] { ap }, new[] { news.Id }, "green");
        Assert.All(Catalog.Enumerate(lib.Document.Spaces[0].Groups[0]), b => Assert.Equal("green", b.Highlight));

        lib.BulkMoveBookmarks(new[] { ap }, Array.Empty<string>(), later.Id, null);
        Assert.Contains(lib.Document.Spaces[0].Groups.Single(g => g.Name == "Later").Bookmarks, b => b.Title == "AP");
        Assert.DoesNotContain(lib.Document.Spaces[0].Groups.Single(g => g.Name == "News").Bookmarks, b => b.Title == "AP");

        lib.AddSpace("Work");
        var work = lib.Document.Spaces.Single(s => s.Name == "Work").Id;
        var newsId = lib.Document.Spaces.Single(s => s.IsMain).Groups.Single(g => g.Name == "News").Id;
        lib.BulkMoveGroups(new[] { newsId }, work);
        Assert.DoesNotContain(lib.Document.Spaces.Single(s => s.IsMain).Groups, g => g.Name == "News");
        Assert.Contains(lib.Document.Spaces.Single(s => s.Id == work).Groups, g => g.Name == "News");

        lib.BulkDelete(new[] { bbc }, new[] { lib.Document.Spaces.Single(s => s.Id == work).Groups.Single(g => g.Name == "News").Id });
        Assert.DoesNotContain(lib.Document.Spaces.SelectMany(s => s.Groups), g => g.Name == "News");

        lib.Undo();
        Assert.Contains(lib.Document.Spaces.SelectMany(s => s.Groups), g => g.Name == "News");
        Assert.Contains(Catalog.AllBookmarks(lib.Document), b => b.Bookmark.Title == "BBC");
        _ = ids;
    }

    [Fact]
    public void Undo_restores_bookmarks_without_reverting_appearance_and_redo_clears()
    {
        using var temp = new TempLibrary();
        var lib = temp.Lib;
        var main = lib.Document.Spaces[0].Id;
        lib.AddGroup(main, "News");
        var group = lib.Document.Spaces[0].Groups[0].Id;
        lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news"), group, null);
        var appearance = lib.Document.Appearance.Copy();
        appearance.Theme = ThemeMode.Dark;
        lib.SetAppearance(appearance);
        Assert.True(lib.CanUndo);
        lib.Undo();
        Assert.Empty(lib.Document.Spaces[0].Groups[0].Bookmarks);
        Assert.Equal(ThemeMode.Dark, lib.Document.Appearance.Theme);
        Assert.True(lib.CanRedo);
        lib.Redo();
        Assert.Equal("BBC", lib.Document.Spaces[0].Groups[0].Bookmarks[0].Title);
        lib.AddBookmark(Sample.Web("AP", "https://apnews.com"), group, null);
        Assert.False(lib.CanRedo);
        Assert.Equal(2, lib.Document.Spaces[0].Groups[0].Bookmarks.Count);
    }

    [Fact]
    public void Drag_and_keyboard_reorder_within_and_across_containers()
    {
        using var temp = new TempLibrary();
        var lib = temp.Lib;
        var main = lib.Document.Spaces[0].Id;
        lib.AddGroup(main, "A");
        lib.AddGroup(main, "B");
        var groups = lib.Document.Spaces[0].Groups;
        lib.NudgeGroup(groups[1].Id, -1);
        Assert.Equal(new[] { "B", "A" }, lib.Document.Spaces[0].Groups.Select(g => g.Name).ToArray());
        Assert.True(lib.NudgeGroup(lib.Document.Spaces[0].Groups[0].Id, -1).Silent);

        lib.AddSpace("Work");
        lib.AddSpace("Personal");
        Assert.Equal(new[] { "Main", "Work", "Personal" }, lib.Document.Spaces.Select(s => s.Name).ToArray());
        lib.NudgeSpace(lib.Document.Spaces[2].Id, -1);
        Assert.Equal(new[] { "Main", "Personal", "Work" }, lib.Document.Spaces.Select(s => s.Name).ToArray());
        var mainId = lib.Document.Spaces.Single(s => s.IsMain).Id;
        lib.NudgeSpace(mainId, 1);
        Assert.Equal("Personal", lib.Document.Spaces[0].Name);
        Assert.True(lib.Document.Spaces[1].IsMain);

        var home = lib.Document.Spaces.Single(s => s.IsMain);
        var first = home.Groups[0];
        lib.AddSubgroup(first.Id, "One", "blue");
        lib.AddSubgroup(first.Id, "Two", "green");
        lib.NudgeSubgroup(first.Subgroups[1].Id, -1);
        Assert.Equal(new[] { "Two", "One" }, lib.Document.Spaces.Single(s => s.IsMain).Groups[0].Subgroups.Select(s => s.Name).ToArray());

        var group = lib.Document.Spaces.Single(s => s.IsMain).Groups[0];
        lib.AddBookmark(Sample.Web("A", "https://a.example"), group.Id, null);
        lib.AddBookmark(Sample.Web("B", "https://b.example"), group.Id, null);
        lib.AddBookmark(Sample.Web("C", "https://c.example"), group.Id, null);
        lib.AddBookmark(Sample.Web("D", "https://d.example"), group.Id, null);
        var list = () => lib.Document.Spaces.Single(s => s.IsMain).Groups[0].Bookmarks;
        var a = list()[0];
        lib.MoveBookmarkTo(a.Id, group.Id, null, 2);
        Assert.Equal(new[] { "B", "A", "C", "D" }, list().Select(b => b.Title).ToArray());
        var d = list()[3];
        lib.MoveBookmarkTo(d.Id, group.Id, null, 1);
        Assert.Equal(new[] { "B", "D", "A", "C" }, list().Select(b => b.Title).ToArray());
        var currentA = list().Single(b => b.Title == "A");
        var noop = lib.MoveBookmarkTo(currentA.Id, group.Id, null, list().FindIndex(b => b.Id == currentA.Id) + 1);
        Assert.True(noop.Ok);
        Assert.Equal(new[] { "B", "D", "A", "C" }, list().Select(b => b.Title).ToArray());
        var firstId = list()[0].Id;
        lib.MoveBookmarkTo(firstId, group.Id, null, list().Count);
        Assert.Equal("B", list()[^1].Title);

        Assert.True(lib.NudgeBookmark(list()[0].Id, -1).Silent);
        lib.NudgeBookmark(list()[0].Id, 1);
        Assert.NotEqual(list()[0].Id, list()[1].Id);

        var subgroup = lib.Document.Spaces.Single(s => s.IsMain).Groups[0].Subgroups[0];
        lib.AddBookmark(Sample.Web("Nested", "https://nested.example"), group.Id, subgroup.Id);
        var nested = lib.Document.Spaces.Single(s => s.IsMain).Groups[0].Subgroups[0].Bookmarks[0];
        lib.MoveBookmarkAcross(nested.Id, -1);
        Assert.Empty(lib.Document.Spaces.Single(s => s.IsMain).Groups[0].Subgroups[0].Bookmarks);
        Assert.Contains(lib.Document.Spaces.Single(s => s.IsMain).Groups[0].Bookmarks, b => b.Title == "Nested");

        var direct = lib.Document.Spaces.Single(s => s.IsMain).Groups[0].Bookmarks[0];
        lib.MoveBookmarkAcross(direct.Id, 1);
        Assert.Contains(lib.Document.Spaces.Single(s => s.IsMain).Groups[0].Subgroups[0].Bookmarks, b => b.Id == direct.Id);

        var other = lib.Document.Spaces.Single(s => s.IsMain).Groups[1];
        var moving = lib.Document.Spaces.Single(s => s.IsMain).Groups[0].Bookmarks[0];
        lib.MoveBookmarkTo(moving.Id, other.Id, null, 0);
        Assert.Equal(moving.Title, lib.Document.Spaces.Single(s => s.IsMain).Groups[1].Bookmarks[0].Title);
    }

    [Fact]
    public void Add_new_rejects_a_missing_group_without_throwing_and_appends_into_the_chosen_group()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News");
        var group = temp.Lib.Document.Spaces[0].Groups[0].Id;
        var added = temp.Lib.AddBookmark(Sample.Web("Gmail", "https://mail.google.com"), group, null);
        Assert.True(added.Ok);
        Assert.Equal("Gmail", temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Title);

        var missing = temp.Lib.AddBookmark(Sample.Web("Nowhere", "https://nowhere.example"), "missing-group", null);
        Assert.False(missing.Ok);
        Assert.Contains("group", missing.Error, StringComparison.OrdinalIgnoreCase);

        var blank = temp.Lib.AddBookmark(Sample.Web("Blank", "https://blank.example"), "  ", null);
        Assert.False(blank.Ok);
        var rejected = temp.Lib.AddBookmark(null, group, null);
        Assert.False(rejected.Ok);
        Assert.False(string.IsNullOrWhiteSpace(rejected.Error));
        Assert.Single(temp.Lib.Document.Spaces[0].Groups[0].Bookmarks);
    }

    [Fact]
    public void Every_group_can_move_to_any_board_index()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        foreach (var name in new[] { "Personal", "News", "Shopping", "Imported" })
            temp.Lib.AddGroup(main, name);
        var ids = temp.Lib.Document.Spaces[0].Groups.Select(g => g.Id).ToList();
        temp.Lib.MoveGroupToSpace(ids[3], main, 0);
        Assert.Equal("Imported", temp.Lib.Document.Spaces[0].Groups[0].Name);
        temp.Lib.MoveGroupToSpace(ids[0], main, 4);
        Assert.Equal("Personal", temp.Lib.Document.Spaces[0].Groups[^1].Name);
        Assert.True(temp.Lib.CanUndo);
        temp.Lib.Undo();
        Assert.Equal("Imported", temp.Lib.Document.Spaces[0].Groups[0].Name);
        Assert.Equal("Personal", temp.Lib.Document.Spaces[0].Groups[1].Name);
        temp.Lib.Undo();
        Assert.Equal("Personal", temp.Lib.Document.Spaces[0].Groups[0].Name);
    }

    [Fact]
    public void Bookmark_editor_can_create_a_destination_group_and_rejects_bad_urls()
    {
        using var temp = new TempLibrary();
        var lib = temp.Lib;
        var main = lib.Document.Spaces[0].Id;
        lib.AddGroup(main, "News");
        var news = lib.Document.Spaces[0].Groups[0].Id;
        var draft = Sample.Web("BBC", "bbc.com/news");
        Assert.True(lib.AddBookmark(draft, news, null).Ok);
        Assert.Equal("https://bbc.com/news", lib.Document.Spaces[0].Groups[0].Bookmarks[0].Url);

        var stored = lib.Document.Spaces[0].Groups[0].Bookmarks[0].Copy();
        stored.Title = "BBC World";
        Assert.True(lib.UpdateBookmark(stored, main, null, null, "Reading").Ok);
        Assert.Empty(lib.Document.Spaces[0].Groups.Single(g => g.Name == "News").Bookmarks);
        Assert.Equal("BBC World", lib.Document.Spaces[0].Groups.Single(g => g.Name == "Reading").Bookmarks[0].Title);

        var bad = Sample.Web("Script", "javascript:alert(1)");
        var rejected = lib.AddBookmark(bad, news, null);
        Assert.False(rejected.Ok);
        Assert.Contains("http", rejected.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Open_all_collects_web_links_in_order_and_reduced_motion_removes_the_delay()
    {
        var group = new Group
        {
            Bookmarks = new List<Bookmark>
            {
                Sample.Web("One", "https://one.example"),
                new() { Title = "Notes", Kind = BookmarkKind.File, Path = @"C:\a.txt" },
                new() { Title = "Ada", Kind = BookmarkKind.Email, EmailTo = "ada@example.com" }
            },
            Subgroups = new List<Subgroup>
            {
                new()
                {
                    Name = "More",
                    Bookmarks = new List<Bookmark>
                    {
                        Sample.Web("Two", "https://two.example"),
                        Sample.Web("Three", "https://three.example")
                    }
                }
            }
        };
        Assert.Equal(new[] { "https://one.example", "https://two.example", "https://three.example" }, LaunchTargets.WebLinks(group).ToArray());
        Assert.Equal(new[] { "https://two.example", "https://three.example" }, LaunchTargets.WebLinks(group.Subgroups[0]).ToArray());
        Assert.Equal(0, LaunchTargets.OpenAllDelayMilliseconds(true));
        Assert.Equal(60, LaunchTargets.OpenAllDelayMilliseconds(false));
        Assert.Equal("mailto:ada@example.com?subject=Hello%20there", Mailto.Build("ada@example.com", "Hello there", null));
        var parsed = Mailto.Parse("mailto:ada@example.com?subject=Hello%20there&body=Hi");
        Assert.Equal(("ada@example.com", "Hello there", "Hi"), parsed);

        var copy = new Bookmark { ShowCopyButton = false };
        Assert.False(LaunchTargets.ShowsCopy(copy, new AppearanceSettings()));
        Assert.True(LaunchTargets.ShowsCopy(copy, new AppearanceSettings { ShowCopyButtons = true }));
        copy.Highlight = "green";
        Assert.Equal("neutral", LaunchTargets.EffectiveHighlight(copy, new AppearanceSettings { Monochrome = true }));
        Assert.Equal("green", LaunchTargets.EffectiveHighlight(copy, new AppearanceSettings()));
    }

    [Fact]
    public void Favicon_cache_names_follow_the_host()
    {
        Assert.Equal("google.com", FaviconStore.HostOf("https://www.Google.com/search?q=1"));
        Assert.Equal("mail.google.com", FaviconStore.HostOf("https://mail.google.com/mail"));
        Assert.Null(FaviconStore.HostOf("not a url"));
        Assert.Null(FaviconStore.HostOf("mailto:ada@example.com"));
        Assert.Equal("google.com.png", FaviconStore.FileNameForHost("www.Google.com"));
        var data = Path.Combine(Path.GetTempPath(), "tabz-data.json");
        var path = FaviconStore.PathFor(data, "https://www.google.com");
        Assert.NotNull(path);
        Assert.EndsWith(Path.Combine("favicons", "google.com.png"), path);
    }

    [Fact]
    public void Folding_a_space_keeps_each_groups_own_collapsed_flag()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News");
        temp.Lib.AddGroup(main, "Work");
        var news = temp.Lib.Document.Spaces[0].Groups[0];
        temp.Lib.SetGroupCollapsed(news.Id, true);
        var undoLabel = temp.Lib.UndoLabel;
        temp.Lib.FoldSpace(main, true);
        Assert.True(temp.Lib.Document.Spaces[0].Folded);
        Assert.True(temp.Lib.Document.Spaces[0].Groups[0].Collapsed);
        Assert.False(temp.Lib.Document.Spaces[0].Groups[1].Collapsed);
        temp.Lib.FoldSpace(main, false);
        Assert.False(temp.Lib.Document.Spaces[0].Folded);
        Assert.True(temp.Lib.Document.Spaces[0].Groups[0].Collapsed);
        Assert.Equal(undoLabel, temp.Lib.UndoLabel);
    }
}
