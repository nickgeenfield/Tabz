namespace Tabz.Tests;

public class MergeAndTemplateTests
{
    [Fact]
    public void Json_merge_keeps_local_structure_and_applies_backup_colours()
    {
        using var temp = new TempLibrary();
        var lib = temp.Lib;
        var main = lib.Document.Spaces[0];
        lib.AddGroup(main.Id, "News");
        var group = lib.Document.Spaces[0].Groups[0];
        lib.AddSubgroup(group.Id, "Wire", "neutral");
        var sub = group.Subgroups[0];
        lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news", "green"), group.Id, sub.Id);
        lib.AddBookmark(Sample.Web("Local only", "https://local.example"), group.Id, null);
        var appearance = lib.Document.Appearance.Copy();
        appearance.Theme = ThemeMode.Dark;
        lib.SetAppearance(appearance);

        var bbc = lib.Document.Spaces[0].Groups[0].Subgroups[0].Bookmarks[0];
        var incoming = DocumentJson.Clone(lib.Document);
        incoming.Appearance.Theme = ThemeMode.Light;
        incoming.Spaces[0].Id = Ids.New();
        incoming.Spaces[0].IsMain = true;
        var wire = incoming.Spaces[0].Groups[0].Subgroups[0];
        wire.DotColor = "purple";
        wire.Bookmarks[0].Id = bbc.Id;
        wire.Bookmarks[0].Highlight = "rose";
        wire.Bookmarks.Add(Sample.Web("Extra", "https://extra.example"));
        incoming.Spaces.Add(new Space
        {
            Id = Ids.New(),
            Name = "Work",
            Groups = new List<Group>
            {
                new()
                {
                    Id = Ids.New(),
                    Name = "Desk",
                    Bookmarks = new List<Bookmark> { Sample.Web("Notion", "https://www.notion.so") }
                }
            }
        });

        var merged = lib.ImportMergeJson(DocumentJson.Serialize(incoming));
        Assert.True(merged.Ok);
        Assert.Equal(ThemeMode.Dark, lib.Document.Appearance.Theme);
        Assert.Single(lib.Document.Spaces, s => s.IsMain);
        var news = lib.Document.Spaces.Single(s => s.IsMain).Groups.Single(g => g.Name == "News");
        Assert.Equal("purple", news.Subgroups[0].DotColor);
        var mergedBbc = news.Subgroups[0].Bookmarks.Single(b => b.Title == "BBC");
        Assert.Equal(bbc.Id, mergedBbc.Id);
        Assert.Equal("rose", mergedBbc.Highlight);
        Assert.Contains(news.Subgroups[0].Bookmarks, b => b.Title == "Extra");
        Assert.Contains(news.Bookmarks, b => b.Title == "Local only");
        Assert.Contains(lib.Document.Spaces, s => s.Name == "Work" && s.Groups[0].Bookmarks[0].Title == "Notion");

        lib.Undo();
        Assert.Equal(ThemeMode.Dark, lib.Document.Appearance.Theme);
        Assert.DoesNotContain(lib.Document.Spaces, s => s.Name == "Work");
        var restored = lib.Document.Spaces[0].Groups[0].Subgroups[0].Bookmarks.Single();
        Assert.Equal("green", restored.Highlight);
        Assert.Equal("neutral", lib.Document.Spaces[0].Groups[0].Subgroups[0].DotColor);
    }

    [Fact]
    public void Merge_does_not_wipe_a_local_highlight_when_the_backup_has_none()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News");
        var group = temp.Lib.Document.Spaces[0].Groups[0].Id;
        temp.Lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news", "green"), group, null);

        var incoming = DocumentJson.Clone(temp.Lib.Document);
        incoming.Spaces[0].Groups[0].Bookmarks[0].Id = Ids.New();
        incoming.Spaces[0].Groups[0].Bookmarks[0].Highlight = null;
        incoming.Spaces[0].Groups[0].Bookmarks.Add(Sample.Web("AP", "https://apnews.com"));

        Assert.True(temp.Lib.ImportMergeJson(DocumentJson.Serialize(incoming)).Ok);
        var bookmarks = temp.Lib.Document.Spaces[0].Groups[0].Bookmarks;
        Assert.Equal("green", bookmarks.Single(b => b.Title == "BBC").Highlight);
        Assert.Contains(bookmarks, b => b.Title == "AP");
    }

    [Fact]
    public void Invalid_json_backup_leaves_the_library_unchanged()
    {
        using var temp = new TempLibrary();
        var before = temp.Lib.ExportJson();
        var result = temp.Lib.ImportMergeJson("{");
        Assert.False(result.Ok);
        Assert.Equal(before, temp.Lib.ExportJson());
        Assert.False(temp.Lib.CanUndo);
    }

    [Fact]
    public void Template_apply_respects_unticked_links_and_can_be_undone()
    {
        using var temp = new TempLibrary();
        temp.Lib.CompleteFirstRun();
        var main = temp.Lib.Document.Spaces[0].Id;
        var enabled = new[] { "everyday.gmail", "everyday.weather" };
        var applied = temp.Lib.ApplyTemplate("everyday", enabled, main);
        Assert.True(applied.Ok);
        Assert.True(temp.Lib.Document.HasCompletedFirstRun);
        var groups = temp.Lib.Document.Spaces[0].Groups;
        Assert.Equal(2, groups.Count);
        var accounts = groups.Single(g => g.Name == "Personal Accounts");
        var google = Assert.Single(accounts.Subgroups);
        Assert.Equal("Google", google.Name);
        Assert.Equal("blue", google.DotColor);
        Assert.Equal("Gmail", Assert.Single(google.Bookmarks).Title);
        Assert.Equal("https://mail.google.com", google.Bookmarks[0].Url);
        var daily = groups.Single(g => g.Name == "Daily Essentials");
        Assert.Equal("Weather & Time", daily.Subgroups[0].Name);
        Assert.Equal("blue", daily.Subgroups[0].DotColor);
        Assert.DoesNotContain(groups, g => g.Name == "Shopping");

        var again = temp.Lib.ApplyTemplate("everyday", enabled, main);
        Assert.False(again.Ok);
        Assert.Equal(2, temp.Lib.Document.Spaces[0].Groups.Count);

        temp.Lib.Undo();
        Assert.Empty(temp.Lib.Document.Spaces[0].Groups);
        Assert.True(temp.Lib.Document.HasCompletedFirstRun);

        Assert.False(temp.Lib.ApplyTemplate("missing", enabled, main).Ok);
        Assert.False(temp.Lib.ApplyTemplate("everyday", Array.Empty<string>(), main).Ok);
        Assert.Equal(10, FontChoices.All.Count);
        Assert.Contains(FontChoices.All, f => f.Category == "Sans");
        Assert.Contains(FontChoices.All, f => f.Category == "Serif");
        Assert.Equal(2, FontChoices.All.Count(f => f.Category == "Mono"));
        Assert.Equal("segoe", FontChoices.ById("nope").Id);
    }
}
