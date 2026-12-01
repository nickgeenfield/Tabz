namespace Tabz.Tests;

public class Build3Tests
{
    [Fact]
    public void Unlocked_tool_returns_to_view_after_one_action()
    {
        var session = new WorkSession();
        session.Select(WorkMode.Edit);
        session.CompleteAction();
        Assert.Equal(WorkMode.View, session.Mode);

        session.Select(WorkMode.Reorder);
        session.CompleteAction();
        Assert.Equal(WorkMode.View, session.Mode);

        session.Select(WorkMode.Bulk);
        session.CompleteAction();
        Assert.Equal(WorkMode.View, session.Mode);
    }

    [Fact]
    public void Locked_tool_stays_until_it_is_unlocked()
    {
        var session = new WorkSession();
        session.ToggleLock();
        session.Select(WorkMode.Bulk);
        session.CompleteAction();
        Assert.Equal(WorkMode.Bulk, session.Mode);
        session.ToggleLock();
        session.CompleteAction();
        Assert.Equal(WorkMode.View, session.Mode);
    }

    [Fact]
    public void Search_dismiss_clears_the_query_and_focus()
    {
        var search = new SearchSession();
        search.Type("gmail");
        Assert.True(search.IsActive);
        search.Dismiss();
        Assert.Equal("", search.Query);
        Assert.False(search.Focused);
        Assert.False(search.IsActive);
    }

    [Fact]
    public void Square_corners_are_crisp_and_rounded_corners_keep_a_radius()
    {
        Assert.Equal(0, CornerMetrics.Radius(CornerStyle.Square, 12));
        Assert.Equal(12, CornerMetrics.Radius(CornerStyle.Rounded, 12));
    }

    [Fact]
    public void Drag_starts_only_after_six_pixels()
    {
        Assert.Equal(6, DragMetrics.Threshold);
        Assert.False(DragMetrics.Passed(6, 0));
        Assert.False(DragMetrics.Passed(0, 6));
        Assert.True(DragMetrics.Passed(7, 0));
        Assert.True(DragMetrics.Passed(0, -7));
    }

    [Fact]
    public void Context_menu_is_not_disposed_before_the_click()
    {
        Assert.False(MenuSafety.DisposeOnClosed);
        var safe = new MenuActionSequence();
        safe.Run(MenuSafety.DisposeOnClosed);
        Assert.True(safe.Clicked);
        Assert.Null(safe.Error);

        var broken = new MenuActionSequence();
        broken.Run(disposeOnClosed: true);
        Assert.False(broken.Clicked);
        Assert.Equal("ObjectDisposedException", broken.Error);
    }

    [Fact]
    public void File_picker_keeps_shortcuts_instead_of_dereferencing_them()
    {
        Assert.False(FilePickerPolicy.DereferenceLinks);
        Assert.True(FilePickerPolicy.ValidateNames);
        Assert.True(FilePickerPolicy.CheckFileExists);
    }

    [Fact]
    public void Highlight_palette_includes_red_yellow_and_orange()
    {
        Assert.True(PaletteColors.IsHighlight("red"));
        Assert.True(PaletteColors.IsHighlight("yellow"));
        Assert.True(PaletteColors.IsHighlight("orange"));
        Assert.Equal("Red", PaletteColors.Label("red"));
        Assert.Equal("Yellow", PaletteColors.Label("yellow"));
        Assert.Equal("Orange", PaletteColors.Label("orange"));
        Assert.True(PaletteColors.IsDot("red"));
        Assert.True(PaletteColors.IsDot("orange"));
    }

    [Fact]
    public void Gradient_presets_cover_at_least_ten_calm_choices()
    {
        Assert.True(Backdrops.Gradients.Count >= 10);
        Assert.Equal(Backdrops.Gradients.Count, Backdrops.Gradients.Select(g => g.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.True(Backdrops.IsGradient("aurora"));
        Assert.True(Backdrops.IsGradient("ink"));
    }

    [Fact]
    public void Square_corners_and_underlined_titles_survive_a_restart()
    {
        using var temp = new TempLibrary();
        var appearance = temp.Lib.Document.Appearance.Copy();
        appearance.Corners = CornerStyle.Square;
        appearance.TitleStyle = GroupTitleStyle.Underlined;
        appearance.ColumnGap = 12;
        temp.Lib.SetAppearance(appearance);

        var opened = Library.Open(temp.Dir);
        Assert.Equal(CornerStyle.Square, opened.Document.Appearance.Corners);
        Assert.Equal(GroupTitleStyle.Underlined, opened.Document.Appearance.TitleStyle);
        Assert.Equal(12, opened.Document.Appearance.ColumnGap);
        Assert.Equal(0, CornerMetrics.Radius(opened.Document.Appearance.Corners, 10));
    }

    [Fact]
    public void Collapse_all_folds_groups_and_subgroups()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News");
        var news = temp.Lib.Document.Spaces[0].Groups[0].Id;
        temp.Lib.AddSubgroup(news, "Wire", "blue");
        temp.Lib.SetSpaceCollapsed(main, true);
        var group = temp.Lib.Document.Spaces[0].Groups[0];
        Assert.True(temp.Lib.Document.Spaces[0].Folded);
        Assert.True(group.Collapsed);
        Assert.True(group.Subgroups[0].Collapsed);

        temp.Lib.SetSpaceCollapsed(main, false);
        group = temp.Lib.Document.Spaces[0].Groups[0];
        Assert.False(temp.Lib.Document.Spaces[0].Folded);
        Assert.False(group.Collapsed);
        Assert.False(group.Subgroups[0].Collapsed);
    }

    [Fact]
    public void Highlighting_bookmarks_uses_an_undoable_label()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News");
        var news = temp.Lib.Document.Spaces[0].Groups[0].Id;
        temp.Lib.AddBookmark(Sample.Web("BBC", "https://bbc.co.uk"), news, null);
        var id = temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Id;
        var op = temp.Lib.BulkHighlight(new[] { id }, Array.Empty<string>(), "orange");
        Assert.True(op.Ok);
        Assert.Equal("Bookmarks highlighted", temp.Lib.LastActionLabel);
        Assert.Equal("orange", temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Highlight);
        temp.Lib.Undo();
        Assert.Null(temp.Lib.Document.Spaces[0].Groups[0].Bookmarks[0].Highlight);
    }

    [Fact]
    public void Subgroup_dot_colours_include_the_expanded_set()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "Travel");
        var group = temp.Lib.Document.Spaces[0].Groups[0].Id;
        var op = temp.Lib.AddSubgroup(group, "Flights", "orange");
        Assert.True(op.Ok);
        Assert.Equal("orange", temp.Lib.Document.Spaces[0].Groups[0].Subgroups[0].DotColor);
    }
}
