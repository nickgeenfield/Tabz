namespace Tabz.Tests;

public class Build5Tests
{
    [Fact]
    public void A_thousand_bookmarks_cull_to_the_viewport_and_scroll_clamps()
    {
        var links = Enumerable.Range(0, 1000).Select(i => new VLink { Id = "b" + i, Title = "Link " + i, Url = "https://example.com/" + i }).ToList();
        var page = VirtualBoard.Compose(
            [new VGroup { Id = "g", Name = "All", Links = links }],
            viewportWidth: 1280,
            columnWidth: 220,
            gap: 16,
            pad: 24,
            singleColumn: false,
            showAll: false,
            expandAll: true,
            query: "",
            pillHeight: 32);
        Assert.True(page.Glyphs.Count > 1000);
        Assert.True(page.ContentHeight > 800);
        var visible = VirtualBoard.Cull(page.Glyphs, scrollY: 0, viewHeight: 700);
        Assert.True(visible.Count < 80);
        Assert.All(visible, glyph => Assert.True(glyph.Bottom >= -48 && glyph.Y <= 748));
        var max = ScrollMath.Max(page.ContentHeight, 700);
        Assert.Equal(max, ScrollMath.Move(max + 400, -50, max));
        Assert.Equal(0, ScrollMath.Move(10, 100, max));
        var lower = VirtualBoard.Cull(page.Glyphs, max, 700);
        Assert.Contains(lower, glyph => glyph.Part == "link" && glyph.Text == "Link 999");
    }

    [Fact]
    public void Wide_virtual_boards_use_more_than_one_column()
    {
        var groups = Enumerable.Range(0, 6).Select(i => new VGroup { Id = "g" + i, Name = "Group " + i }).ToList();
        var page = VirtualBoard.Compose(groups, 1600, 208, 16, 28, false, false, false, "", 32);
        Assert.True(page.Columns >= 3);
        var headers = page.Glyphs.Where(g => g.Part == "group").Select(g => g.X).Distinct().ToList();
        Assert.True(headers.Count >= 3);
    }

    [Fact]
    public void Promoting_a_subgroup_makes_a_group_and_undoes()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "Shows");
        var shows = temp.Lib.Document.Spaces[0].Groups[0].Id;
        temp.Lib.AddSubgroup(shows, "Dr Who", "blue");
        var sub = temp.Lib.Document.Spaces[0].Groups[0].Subgroups[0].Id;
        temp.Lib.AddBookmark(Sample.Web("Daleks", "https://example.com/daleks"), shows, sub);
        var op = temp.Lib.PromoteSubgroup(sub);
        Assert.True(op.Ok);
        var space = temp.Lib.Document.Spaces[0];
        Assert.Empty(space.Groups[0].Subgroups);
        Assert.Equal("Dr Who", space.Groups[1].Name);
        Assert.Equal("Daleks", space.Groups[1].Bookmarks[0].Title);
        temp.Lib.Undo();
        Assert.Single(temp.Lib.Document.Spaces[0].Groups);
        Assert.Equal("Dr Who", temp.Lib.Document.Spaces[0].Groups[0].Subgroups[0].Name);
        Assert.Equal("Daleks", temp.Lib.Document.Spaces[0].Groups[0].Subgroups[0].Bookmarks[0].Title);
    }

    [Fact]
    public void Adding_a_group_can_include_its_first_subgroup()
    {
        using var temp = new TempLibrary();
        var main = temp.Lib.Document.Spaces[0].Id;
        var op = temp.Lib.AddGroup(main, "Travel", "Flights", "orange");
        Assert.True(op.Ok);
        var group = temp.Lib.Document.Spaces[0].Groups[0];
        Assert.Equal("Travel", group.Name);
        Assert.Equal("Flights", group.Subgroups[0].Name);
        Assert.Equal("orange", group.Subgroups[0].DotColor);
        temp.Lib.Undo();
        Assert.Empty(temp.Lib.Document.Spaces[0].Groups);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    public void Add_bookmark_and_add_group_layouts_do_not_overlap(float scale)
    {
        var width = (int)Math.Round(520 * scale);
        foreach (var field in new[] { DialogField.Website, DialogField.File, DialogField.Email })
        {
            var slots = BookmarkDialogLayout.Measure(scale, width, field);
            Assert.False(BookmarkDialogLayout.HasOverlap(slots));
            Assert.Contains(slots, slot => slot.Name == "segment");
            Assert.Contains(slots, slot => slot.Name == "helper");
            Assert.Contains(slots, slot => slot.Name == "highlight");
            var save = slots.Single(slot => slot.Name == "save");
            Assert.True(save.Bounds.Width > 200 * scale);
        }
        var group = GroupDialogLayout.Measure(scale, width);
        Assert.False(BookmarkDialogLayout.HasOverlap(group));
        Assert.True(group.Single(slot => slot.Name == "subgroup").Bounds.Top > group.Single(slot => slot.Name == "name").Bounds.Bottom);
    }

    [Fact]
    public void Narrow_empty_states_stack_the_actions_under_the_heading()
    {
        var slots = EmptySpaceLayout.Measure(1.5f, 280, 640);
        Assert.False(EmptySpaceLayout.HasOverlap(slots));
        var heading = slots.Single(slot => slot.Name == "heading");
        var add = slots.Single(slot => slot.Name == "add");
        var import = slots.Single(slot => slot.Name == "import");
        Assert.True(heading.Bounds.Bottom < add.Bounds.Top);
        Assert.True(add.Bounds.Bottom < import.Bounds.Top);
        Assert.True(heading.Bounds.Right <= 280);
    }

    [Fact]
    public void Toolbar_pngs_exist_for_light_and_dark()
    {
        var root = RepoRoot();
        foreach (var name in ToolbarIconSet.Names)
        {
            foreach (var theme in new[] { "light", "dark" })
            {
                var path = Path.Combine(root, "src", "Tabz.App", "Assets", "toolbar", theme, name + ".png");
                Assert.True(File.Exists(path), path);
                var header = File.ReadAllBytes(path).AsSpan(0, 8).ToArray();
                Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, header);
            }
        }
    }

    [Fact]
    public void Lock_keeps_a_mode_and_an_unlocked_action_returns_to_view()
    {
        var session = new WorkSession();
        session.Select(WorkMode.Reorder);
        session.CompleteAction();
        Assert.Equal(WorkMode.View, session.Mode);
        session.ToggleLock();
        session.Select(WorkMode.Edit);
        session.CompleteAction();
        Assert.Equal(WorkMode.Edit, session.Mode);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Tabz.sln")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Could not find the repository root.");
    }
}
