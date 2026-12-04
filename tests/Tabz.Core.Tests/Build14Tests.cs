namespace Tabz.Tests;

public class Build14Tests
{
    [Fact]
    public void Delete_key_skips_text_fields_and_uses_the_selection_when_there_is_one()
    {
        Assert.Equal(DeleteKeyTarget.None, DeleteKey.Choose(typingInText: true, selectedCount: 3, hasFocusedItem: true));
        Assert.Equal(DeleteKeyTarget.Selection, DeleteKey.Choose(typingInText: false, selectedCount: 2, hasFocusedItem: true));
        Assert.Equal(DeleteKeyTarget.FocusedItem, DeleteKey.Choose(typingInText: false, selectedCount: 0, hasFocusedItem: true));
        Assert.Equal(DeleteKeyTarget.None, DeleteKey.Choose(typingInText: false, selectedCount: 0, hasFocusedItem: false));
    }

    [Fact]
    public void Deleting_a_selected_bookmark_matches_the_menu_and_undoes()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News");
        var group = temp.Lib.Document.Spaces[0].Groups[0].Id;
        temp.Lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news"), group, null);
        temp.Lib.AddBookmark(Sample.Web("Maps", "https://maps.example/"), group, null);
        var first = temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Id;
        var second = temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[1].Id;

        Assert.True(temp.Lib.DeleteBookmark(first).Ok);
        Assert.Equal("Maps", Assert.Single(temp.Lib.Document.Spaces[0].Groups[0].Bookmarks).Title);
        temp.Lib.Undo();
        Assert.Equal(2, temp.Lib.Document.Spaces[0].Groups[0].Bookmarks.Count);

        Assert.True(temp.Lib.BulkDelete(new[] { first, second }, Array.Empty<string>()).Ok);
        Assert.Empty(temp.Lib.Document.Spaces[0].Groups[0].Bookmarks);
        temp.Lib.Undo();
        Assert.Equal(2, temp.Lib.Document.Spaces[0].Groups[0].Bookmarks.Count);
    }

    [Fact]
    public void Colour_menu_ticks_the_current_blob_and_undoes()
    {
        Assert.True(ColourMenu.IsTicked(null, null));
        Assert.True(ColourMenu.IsTicked("rose", "rose"));
        Assert.False(ColourMenu.IsTicked("rose", null));
        Assert.False(ColourMenu.IsTicked(null, "blue"));
        Assert.Contains("rose", PaletteColors.Highlights);
        Assert.Contains("blue", PaletteColors.GroupSwatches);

        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News", null, null, "blue");
        var group = temp.Lib.Document.Spaces[0].Groups[0];
        temp.Lib.AddBookmark(Sample.Web("BBC", "https://www.bbc.com/news"), group.Id, null);
        var bookmark = temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Id;

        Assert.True(temp.Lib.SetHighlight(bookmark, "rose").Ok);
        Assert.Equal("rose", temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Highlight);
        Assert.True(temp.Lib.SetHighlight(bookmark, null).Ok);
        Assert.Null(temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Highlight);
        temp.Lib.Undo();
        Assert.Equal("rose", temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Highlight);

        Assert.True(temp.Lib.SetGroupColor(group.Id, "green").Ok);
        Assert.Equal("green", temp.Lib.Document.Spaces[0].Groups[0].Color);
        Assert.Equal("News", temp.Lib.Document.Spaces[0].Groups[0].Name);
        temp.Lib.Undo();
        Assert.Equal("blue", temp.Lib.Document.Spaces[0].Groups[0].Color);
        Assert.True(temp.Lib.SetGroupColor(group.Id, null).Ok);
        Assert.Equal("", temp.Lib.Document.Spaces[0].Groups[0].Color);
    }
}
