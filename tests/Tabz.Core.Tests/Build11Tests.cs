namespace Tabz.Tests;

public class Build11Tests
{
    [Fact]
    public void Flow_wraps_bookmarks_across_the_board_and_undoes()
    {
        var links = Enumerable.Range(0, 6).Select(i => new VLink
        {
            Id = "b" + i,
            Title = "Link " + i,
            Url = "https://example.com/" + i
        }).ToList();
        var flowing = new VGroup { Id = "flow", Name = "Reading", Flow = true, Links = links };
        var column = new VGroup { Id = "col", Name = "News", Links = [new VLink { Id = "n", Title = "BBC", Url = "https://bbc.example" }] };
        var page = VirtualBoard.Compose([flowing, column], 1200, 200, 16, 24, false, false, true, "", 32);
        var header = page.Glyphs.First(g => g.Part == "group" && g.Id == "flow");
        Assert.True(header.W > 800);
        var tiles = page.Glyphs.Where(g => g.Part == "link" && g.GroupId == "flow").OrderBy(g => g.Index).ToList();
        Assert.Equal(6, tiles.Count);
        Assert.True(tiles.Select(t => t.X).Distinct().Count() >= 3);
        Assert.Equal(tiles[0].Y, tiles[1].Y);
        Assert.True(tiles[0].Y > header.Bottom);
        var wrapped = tiles.First(t => t.Y > tiles[0].Y);
        Assert.Equal(tiles[0].X, wrapped.X);
        var news = page.Glyphs.First(g => g.Part == "group" && g.Id == "col");
        Assert.True(news.W < header.W / 2);
        Assert.True(news.Y > header.Y);
        var hit = VirtualBoard.Hit(page.Glyphs, wrapped.X + 8, wrapped.Y + 8);
        Assert.Equal(wrapped.Id, hit?.Id);

        var collapsed = new VGroup { Id = "flow", Name = "Reading", Flow = true, Collapsed = true, Links = links };
        var shut = VirtualBoard.Compose([collapsed], 1200, 200, 16, 24, false, false, false, "", 32);
        Assert.DoesNotContain(shut.Glyphs, g => g.Part == "link");

        var found = VirtualBoard.Compose([flowing], 1200, 200, 16, 24, false, false, true, "Link 4", 32);
        Assert.Contains(found.Glyphs, g => g.Part == "link" && g.Text == "Link 4");
        Assert.DoesNotContain(found.Glyphs, g => g.Part == "link" && g.Text == "Link 0");

        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "Reading");
        var group = temp.Lib.Document.Spaces[0].Groups[0];
        temp.Lib.AddBookmark(Sample.Web("One", "https://one.example"), group.Id, null);
        temp.Lib.AddBookmark(Sample.Web("Two", "https://two.example"), group.Id, null);
        Assert.False(group.Flow);
        Assert.True(temp.Lib.ToggleGroupFlow(group.Id).Ok);
        Assert.True(temp.Lib.Document.Spaces[0].Groups[0].Flow);
        Assert.True(temp.Lib.ToggleSpaceFlow(main).Ok);
        Assert.True(temp.Lib.Document.Spaces[0].Flow);
        Assert.True(FlowRules.Shows(true, true, false));
        temp.Lib.Undo();
        Assert.False(Library.Open(temp.Dir).Document.Spaces[0].Flow);
        Assert.True(Library.Open(temp.Dir).Document.Spaces[0].Groups[0].Flow);
        Assert.Equal(2, Library.Open(temp.Dir).Document.Spaces[0].Groups[0].Bookmarks.Count);
    }

    [Fact]
    public void Flow_sits_between_select_and_lock_and_paints_its_own_pill()
    {
        var idle = ModeTrayLayout.Compose(false, WorkMode.View, false);
        var ids = idle.Segments.Select(s => s.Id).ToArray();
        Assert.Equal(new[] { "view", "edit", "reorder", "select", "flow", "lock" }, ids);
        var select = idle.Segments.Single(s => s.Id == "select");
        var flow = idle.Segments.Single(s => s.Id == "flow");
        var locked = idle.Segments.Single(s => s.Id == "lock");
        Assert.True(select.Bounds.Right <= flow.Bounds.Left);
        Assert.True(flow.Bounds.Right <= locked.Bounds.Left);
        Assert.False(flow.Active);
        var on = ModeTrayLayout.Compose(false, WorkMode.Edit, true, flow: true);
        Assert.Equal(3, on.ActivePills.Count);
        Assert.Contains(on.Segments, s => s.Id == "flow" && s.Active && s.Opacity == 1f);
        Assert.Contains(on.Segments, s => s.Id == "edit" && s.Active);
        Assert.Contains(on.Segments, s => s.Id == "lock" && s.Active);
        Assert.True(ModeTrayLayout.NeedsRepaint(WorkMode.View, false, WorkMode.View, false, false, true));
        Assert.Equal("flow", ModeTrayLayout.Hit(on, flow.Bounds.Left + 4, flow.Bounds.Top + 4));
    }

    [Fact]
    public void Restore_defaults_changes_one_section_and_leaves_bookmarks()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News");
        temp.Lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news"), temp.Lib.Document.Spaces[0].Groups[0].Id, null);

        var look = temp.Lib.Document.Appearance.Copy();
        look.Theme = ThemeMode.Dark;
        look.FontId = "georgia";
        look.Icons = IconMode.Glyphs;
        look.ColumnGap = 40;
        look.BackgroundPreset = "sage";
        temp.Lib.SetAppearance(look);
        var settings = temp.Lib.Document.Settings.Copy();
        settings.MinimizeToTray = true;
        settings.DropboxBackupEnabled = true;
        settings.DropboxBackupFolder = @"D:\Dropbox\Tabz";
        settings.Layout = DesktopLayout.Sidebar;
        temp.Lib.SetSettings(settings);

        var groups = temp.Lib.Document.Appearance.Copy();
        SectionDefaults.Groups(groups);
        temp.Lib.SetAppearance(groups);
        var afterGroups = temp.Lib.Document.Appearance;
        Assert.Equal(IconMode.Favicons, afterGroups.Icons);
        Assert.Equal(16, afterGroups.ColumnGap);
        Assert.Equal(ThemeMode.Dark, afterGroups.Theme);
        Assert.Equal("sage", afterGroups.BackgroundPreset);
        Assert.True(temp.Lib.Document.Settings.MinimizeToTray);

        var appearance = temp.Lib.Document.Appearance.Copy();
        SectionDefaults.Appearance(appearance);
        temp.Lib.SetAppearance(appearance);
        Assert.Equal(ThemeMode.System, temp.Lib.Document.Appearance.Theme);
        Assert.Equal(IconMode.Favicons, temp.Lib.Document.Appearance.Icons);

        var bookmarks = temp.Lib.Document.Appearance.Copy();
        SectionDefaults.Bookmarks(bookmarks);
        temp.Lib.SetAppearance(bookmarks);
        Assert.Null(temp.Lib.Document.Appearance.BackgroundPreset);
        Assert.Equal(ThemeMode.System, temp.Lib.Document.Appearance.Theme);

        var window = temp.Lib.Document.Settings.Copy();
        SectionDefaults.Window(window);
        temp.Lib.SetSettings(window);
        Assert.False(temp.Lib.Document.Settings.MinimizeToTray);
        Assert.Equal(DesktopLayout.Main, temp.Lib.Document.Settings.Layout);
        Assert.True(temp.Lib.Document.Settings.DropboxBackupEnabled);

        var backup = temp.Lib.Document.Settings.Copy();
        SectionDefaults.Backup(backup);
        temp.Lib.SetSettings(backup);
        Assert.False(temp.Lib.Document.Settings.DropboxBackupEnabled);
        Assert.Null(temp.Lib.Document.Settings.DropboxBackupFolder);
        Assert.Equal("BBC", temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Title);
        Assert.Equal("News", temp.Lib.Document.Spaces[0].Groups[0].Name);
    }

    [Fact]
    public void Opening_a_v1_file_keeps_bookmarks_and_writes_a_backup_first()
    {
        using var temp = new TempLibrary();
        const string v1 = """
            {
              "version": 1,
              "activeSpaceId": "space-main",
              "hasCompletedFirstRun": true,
              "spaces": [
                {
                  "id": "space-main",
                  "name": "Main",
                  "isMain": true,
                  "groups": [
                    {
                      "id": "group-news",
                      "name": "News",
                      "color": "rose",
                      "bookmarks": [
                        { "id": "mark-bbc", "title": "BBC", "kind": "web", "url": "https://www.bbc.com/news" },
                        { "id": "mark-maps", "title": "Maps", "kind": "web", "url": "https://maps.example/" }
                      ],
                      "subgroups": [
                        {
                          "id": "sub-wire",
                          "name": "Wire",
                          "dotColor": "blue",
                          "bookmarks": [
                            { "id": "mark-ars", "title": "Ars", "kind": "web", "url": "https://arstechnica.com/" }
                          ]
                        }
                      ]
                    }
                  ]
                }
              ]
            }
            """;
        File.WriteAllText(temp.Lib.DataFilePath, v1);
        var opened = Library.Open(temp.Dir);
        var group = opened.Document.Spaces.Single(s => s.IsMain).Groups.Single();
        Assert.Equal("News", group.Name);
        Assert.Equal("rose", group.Color);
        Assert.False(group.Flow);
        Assert.False(opened.Document.Spaces[0].Flow);
        Assert.Equal(new[] { "BBC", "Maps" }, group.Bookmarks.Select(b => b.Title).ToArray());
        Assert.Equal("Ars", group.Subgroups.Single().Bookmarks.Single().Title);
        Assert.Equal(DocumentJson.CurrentVersion, opened.Document.Version);
        var backup = Directory.EnumerateFiles(temp.Dir, "* tabz-data before v1.1.json").Single();
        var original = File.ReadAllText(backup);
        Assert.Contains("\"version\": 1", original);
        Assert.Contains("BBC", original);
        Assert.Contains("Ars", original);
        Assert.Contains("BBC", File.ReadAllText(opened.DataFilePath));
        Assert.DoesNotContain(backup, "tabz-data.json", StringComparison.OrdinalIgnoreCase);
    }
}
