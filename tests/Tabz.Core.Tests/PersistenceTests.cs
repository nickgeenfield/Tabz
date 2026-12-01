namespace Tabz.Tests;

public class PersistenceTests
{
    [Fact]
    public void New_library_writes_a_main_space()
    {
        using var temp = new TempLibrary();
        var file = temp.Lib.DataFilePath;
        Assert.True(File.Exists(file));
        var text = File.ReadAllText(file);
        Assert.Equal((byte)'{', File.ReadAllBytes(file)[0]);
        Assert.Contains('\n', text);
        Assert.Contains("\"isMain\": true", text);
        Assert.Contains("\"name\": \"Main\"", text);
        Assert.False(Directory.EnumerateFiles(temp.Dir, "*.tmp").Any());
        Assert.Equal("Main", Assert.Single(temp.Lib.Document.Spaces).Name);
        Assert.True(temp.Lib.Document.Spaces[0].IsMain);
    }

    [Fact]
    public void Atomic_begin_keeps_the_previous_file_until_commit()
    {
        var dir = Path.Combine(Path.GetTempPath(), "tabz-atomic-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "tabz-data.json");
            AtomicFile.Write(path, "one");
            var tmp = AtomicFile.Begin(path, "two");
            Assert.Equal("one", File.ReadAllText(path));
            Assert.True(File.Exists(tmp));
            AtomicFile.Commit(path, tmp);
            Assert.Equal("two", File.ReadAllText(path));
            Assert.False(File.Exists(tmp));
            Assert.False(Directory.EnumerateFiles(dir, "*.tmp").Any());
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Save_and_reopen_preserves_structure_appearance_and_fold_state()
    {
        using var temp = new TempLibrary();
        var lib = temp.Lib;
        var main = lib.Document.Spaces[0].Id;
        lib.AddGroup(main, "News & Reading");
        var group = lib.Document.Spaces[0].Groups[0];
        lib.AddSubgroup(group.Id, "Wire", "rose");
        var sub = group.Subgroups[0];
        lib.AddBookmark(new Bookmark
        {
            Title = "BBC",
            Kind = BookmarkKind.Web,
            Url = "https://www.bbc.com/news",
            Highlight = "blue",
            ShowCopyButton = true
        }, group.Id, sub.Id);
        lib.AddBookmark(new Bookmark
        {
            Title = "Quarterly",
            Kind = BookmarkKind.File,
            Path = @"C:\My Notes\Q3.pdf"
        }, group.Id, null);
        lib.AddBookmark(new Bookmark
        {
            Title = "Ada",
            Kind = BookmarkKind.Email,
            EmailTo = "ada@example.com",
            EmailSubject = "Hello & goodbye",
            EmailBody = "Line 1\nLine 2"
        }, group.Id, null);
        lib.AddSpace("Work");
        lib.SetGroupCollapsed(group.Id, true);
        lib.FoldSpace(main, true);
        var appearance = lib.Document.Appearance.Copy();
        appearance.Theme = ThemeMode.Dark;
        appearance.FontId = "georgia";
        appearance.Density = Density.Compact;
        appearance.Corners = CornerStyle.Square;
        appearance.Background = BackgroundStyle.Dots;
        appearance.TitleStyle = GroupTitleStyle.Underlined;
        appearance.Surface = GroupSurfaceStyle.Separated;
        appearance.Columns = ColumnLayout.Fixed;
        appearance.ColumnCount = 99;
        appearance.FixedColumnWidth = 40;
        appearance.Icons = IconMode.Glyphs;
        appearance.ShowCopyButtons = true;
        appearance.ReducedMotion = true;
        appearance.Monochrome = true;
        lib.SetAppearance(appearance);
        var settings = lib.Document.Settings.Copy();
        settings.Layout = DesktopLayout.Sidebar;
        settings.SearchAllSpaces = true;
        settings.WindowWidth = 1100;
        settings.WindowHeight = 700;
        settings.WindowX = 12;
        settings.WindowY = 24;
        settings.WindowMaximized = true;
        lib.SetSettings(settings);

        var opened = Library.Open(temp.Dir);
        var space = opened.Document.Spaces.Single(s => s.IsMain);
        var work = opened.Document.Spaces.Single(s => s.Name == "Work");
        Assert.Equal(work.Id, opened.Document.ActiveSpaceId);
        var news = space.Groups.Single(g => g.Name == "News & Reading");
        Assert.True(news.Collapsed);
        Assert.True(space.Folded);
        var wire = Assert.Single(news.Subgroups);
        Assert.Equal("Wire", wire.Name);
        Assert.Equal("rose", wire.DotColor);
        var bbc = Assert.Single(wire.Bookmarks);
        Assert.Equal("BBC", bbc.Title);
        Assert.Equal("https://www.bbc.com/news", bbc.Url);
        Assert.Equal("blue", bbc.Highlight);
        Assert.True(bbc.ShowCopyButton);
        var file = news.Bookmarks.Single(b => b.Kind == BookmarkKind.File);
        Assert.Equal(@"C:\My Notes\Q3.pdf", file.Path);
        var mail = news.Bookmarks.Single(b => b.Kind == BookmarkKind.Email);
        Assert.Equal("ada@example.com", mail.EmailTo);
        Assert.Equal("Hello & goodbye", mail.EmailSubject);
        Assert.Equal("Line 1\nLine 2", mail.EmailBody);

        Assert.Equal(ThemeMode.Dark, opened.Document.Appearance.Theme);
        Assert.Equal("georgia", opened.Document.Appearance.FontId);
        Assert.Equal(Density.Compact, opened.Document.Appearance.Density);
        Assert.Equal(CornerStyle.Square, opened.Document.Appearance.Corners);
        Assert.Equal(BackgroundStyle.Dots, opened.Document.Appearance.Background);
        Assert.Equal(GroupTitleStyle.Underlined, opened.Document.Appearance.TitleStyle);
        Assert.Equal(GroupSurfaceStyle.Separated, opened.Document.Appearance.Surface);
        Assert.Equal(ColumnLayout.Fixed, opened.Document.Appearance.Columns);
        Assert.Equal(8, opened.Document.Appearance.ColumnCount);
        Assert.Equal(160, opened.Document.Appearance.FixedColumnWidth);
        appearance.ColumnGap = 12;
        appearance.BackgroundPreset = "sage";
        appearance.GradientPreset = "tide";
        appearance.ImageFit = ImageFit.Tile;
        lib.SetAppearance(appearance);
        opened = Library.Open(temp.Dir);
        Assert.Equal(12, opened.Document.Appearance.ColumnGap);
        Assert.Equal("sage", opened.Document.Appearance.BackgroundPreset);
        Assert.Equal("tide", opened.Document.Appearance.GradientPreset);
        Assert.Equal(ImageFit.Tile, opened.Document.Appearance.ImageFit);
        var clamped = opened.Document.Appearance.Copy();
        clamped.ColumnGap = 0;
        clamped.BackgroundPreset = "nope";
        opened.Document.Appearance = clamped;
        DocumentJson.EnsureInvariants(opened.Document);
        Assert.Equal(16, opened.Document.Appearance.ColumnGap);
        Assert.Null(opened.Document.Appearance.BackgroundPreset);
        Assert.Equal(IconMode.Glyphs, opened.Document.Appearance.Icons);
        Assert.True(opened.Document.Appearance.ShowCopyButtons);
        Assert.True(opened.Document.Appearance.ReducedMotion);
        Assert.True(opened.Document.Appearance.Monochrome);
        Assert.Equal(DesktopLayout.Sidebar, opened.Document.Settings.Layout);
        Assert.True(opened.Document.Settings.SearchAllSpaces);
        Assert.Equal(1100, opened.Document.Settings.WindowWidth);
        Assert.Equal(700, opened.Document.Settings.WindowHeight);
        Assert.Equal(12, opened.Document.Settings.WindowX);
        Assert.Equal(24, opened.Document.Settings.WindowY);
        Assert.True(opened.Document.Settings.WindowMaximized);
        Assert.False(Directory.EnumerateFiles(temp.Dir, "*.tmp").Any());
    }

    [Fact]
    public void Corrupt_file_is_quarantined_and_a_fresh_main_is_written()
    {
        using var temp = new TempLibrary();
        File.WriteAllText(temp.Lib.DataFilePath, "{");
        var opened = Library.Open(temp.Dir);
        Assert.NotNull(opened.RecoveredFrom);
        Assert.True(File.Exists(opened.RecoveredFrom));
        Assert.Equal("{", File.ReadAllText(opened.RecoveredFrom).Trim());
        Assert.Equal("Main", Assert.Single(opened.Document.Spaces).Name);
        Assert.Contains("\"isMain\": true", File.ReadAllText(opened.DataFilePath));
    }

    [Fact]
    public void Missing_main_is_restored_and_duplicate_ids_are_split()
    {
        using var temp = new TempLibrary();
        var notes = TabzDocument.CreateNew();
        notes.Spaces[0].Name = "Notes";
        notes.Spaces[0].IsMain = false;
        File.WriteAllText(temp.Lib.DataFilePath, DocumentJson.Serialize(notes));
        var restored = Library.Open(temp.Dir);
        Assert.Contains(restored.Document.Spaces, s => s.IsMain && s.Name == "Main");
        Assert.Contains(restored.Document.Spaces, s => s.Name == "Notes" && !s.IsMain);

        var named = TabzDocument.CreateNew();
        named.Spaces[0].IsMain = false;
        named.Spaces[0].Name = "Main";
        File.WriteAllText(temp.Lib.DataFilePath, DocumentJson.Serialize(named));
        var kept = Library.Open(temp.Dir);
        var only = Assert.Single(kept.Document.Spaces);
        Assert.True(only.IsMain);
        Assert.Equal("Main", only.Name);

        var lib = temp.Lib;
        var main = lib.Document.ActiveSpaceId;
        lib.AddGroup(main, "News");
        var group = lib.Document.Spaces.Single(s => s.IsMain).Groups.Single(g => g.Name == "News");
        lib.AddBookmark(Sample.Web("One", "https://one.example"), group.Id, null);
        lib.AddBookmark(Sample.Web("Two", "https://two.example"), group.Id, null);
        var json = File.ReadAllText(lib.DataFilePath);
        var bookmarks = lib.Document.Spaces.Single(s => s.Id == main).Groups.Single(g => g.Id == group.Id).Bookmarks;
        json = json.Replace(bookmarks[1].Id, bookmarks[0].Id);
        File.WriteAllText(lib.DataFilePath, json);
        var deduped = Library.Open(temp.Dir);
        var pair = deduped.Document.Spaces.SelectMany(s => s.Groups).SelectMany(g => g.Bookmarks).ToList();
        Assert.Equal(2, pair.Count);
        Assert.NotEqual(pair[0].Id, pair[1].Id);
        Assert.Contains(pair, b => b.Title == "One");
        Assert.Contains(pair, b => b.Title == "Two");
    }

    [Fact]
    public void Custom_data_path_is_remembered_beside_the_app_and_favicons_follow()
    {
        using var temp = new TempLibrary();
        var lib = temp.Lib;
        var main = lib.Document.Spaces[0].Id;
        lib.AddGroup(main, "News");
        var group = lib.Document.Spaces[0].Groups[0].Id;
        lib.AddBookmark(Sample.Web("Before", "https://before.example"), group, null);
        Directory.CreateDirectory(lib.FaviconDirectory);
        File.WriteAllBytes(Path.Combine(lib.FaviconDirectory, "before.example.png"), new byte[] { 1, 2, 3 });

        var custom = Path.Combine(temp.Dir, "custom", "tabz-data.json");
        var moved = lib.SetDataFilePath(custom);
        Assert.True(moved.Ok);
        lib.AddBookmark(Sample.Web("After", "https://after.example"), group, null);
        Assert.True(File.Exists(Path.Combine(temp.Dir, DataLocator.PointerName)));
        Assert.True(File.Exists(Path.Combine(lib.FaviconDirectory, "before.example.png")));

        var opened = Library.Open(temp.Dir);
        var titles = opened.Document.Spaces.SelectMany(s => s.Groups).SelectMany(g => g.Bookmarks).Select(b => b.Title).ToList();
        Assert.Contains("Before", titles);
        Assert.Contains("After", titles);
        Assert.Equal(Path.GetFullPath(custom), Path.GetFullPath(opened.DataFilePath));

        var back = opened.SetDataFilePath(DataLocator.DefaultFile(temp.Dir));
        Assert.True(back.Ok);
        Assert.False(File.Exists(Path.Combine(temp.Dir, DataLocator.PointerName)));
        var again = Library.Open(temp.Dir);
        Assert.Equal(Path.GetFullPath(DataLocator.DefaultFile(temp.Dir)), Path.GetFullPath(again.DataFilePath));
        Assert.Contains(again.Document.Spaces.SelectMany(s => s.Groups).SelectMany(g => g.Bookmarks), b => b.Title == "After");
    }

    [Fact]
    public void Main_cannot_be_deleted_and_deleting_the_active_space_returns_to_main()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        var denied = temp.Lib.DeleteSpace(main);
        Assert.False(denied.Ok);
        Assert.Contains("Main", denied.Error);
        Assert.Single(temp.Lib.Document.Spaces);

        temp.Lib.AddSpace("Work");
        var work = temp.Lib.Document.Spaces.Single(s => s.Name == "Work");
        Assert.Equal(work.Id, temp.Lib.Document.ActiveSpaceId);
        temp.Lib.DeleteSpace(work.Id);
        Assert.Equal(main, temp.Lib.Document.ActiveSpaceId);
        Assert.DoesNotContain(temp.Lib.Document.Spaces, s => s.Name == "Work");
    }

    [Fact]
    public void Collapse_is_saved_without_consuming_undo()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News");
        var group = temp.Lib.Document.Spaces[0].Groups[0];
        temp.Lib.AddSubgroup(group.Id, "Wire", "blue");
        var undoLabel = temp.Lib.UndoLabel;
        temp.Lib.SetGroupCollapsed(group.Id, true);
        temp.Lib.SetSubgroupCollapsed(group.Subgroups[0].Id, true);
        Assert.Equal(undoLabel, temp.Lib.UndoLabel);
        var opened = Library.Open(temp.Dir);
        var saved = opened.Document.Spaces[0].Groups[0];
        Assert.True(saved.Collapsed);
        Assert.True(saved.Subgroups[0].Collapsed);
    }
}
