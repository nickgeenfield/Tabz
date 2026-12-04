namespace Tabz;

public static class SpaceLook
{
    public static AppearanceSettings Effective(Space space, AppearanceSettings global)
    {
        if (space.OwnBackground == null) return global;
        var look = global.Copy();
        if (space.OwnBackground == false)
        {
            look.Background = BackgroundStyle.Solid;
            look.BackgroundPreset = null;
            look.GradientPreset = null;
            look.BackgroundImagePath = null;
            return look;
        }
        look.Background = space.Background;
        look.BackgroundPreset = space.BackgroundPreset;
        look.GradientPreset = space.GradientPreset;
        look.BackgroundImagePath = space.BackgroundImagePath;
        look.ImageFit = space.ImageFit;
        return look;
    }
}

public static class EmptyActions
{
    public static string? Hit(float scale, int width, int height, int x, int y, bool searching)
    {
        foreach (var slot in EmptySpaceLayout.Measure(scale, Math.Max(1, width), Math.Max(1, height)))
        {
            if (searching && slot.Name is "add" or "import") continue;
            var box = slot.Bounds;
            if (x < box.Left || x >= box.Right || y < box.Top || y >= box.Bottom) continue;
            if (slot.Name is "add" or "import") return slot.Name;
        }
        return null;
    }
}

public readonly record struct DropSite(string? GroupId, string? SubgroupId, int BookmarkIndex, int GroupIndex);

public readonly record struct DropMark(int X, int Y, int W);

public static class BookmarkClip
{
    public static Bookmark? Current { get; private set; }

    public static void Remember(Bookmark source)
    {
        Current = source.Copy();
        Current.Id = "";
    }

    public static Bookmark? PasteDraft()
    {
        if (Current == null) return null;
        var copy = Current.Copy();
        copy.Id = Ids.New();
        return copy;
    }

    public static bool HasBookmark => Current != null;
}

public static class ToolbarIconSet
{
    public static readonly string[] Names =
    [
        "sidebar", "collapse_all", "expand_all", "view", "edit", "reorder", "select",
        "lock_open", "lock_closed", "flow", "styling", "theme", "import", "add", "search", "copy"
    ];
}

public static class Motion
{
    public const int HoverMilliseconds = 140;

    public static float EaseOut(float t)
    {
        var x = Math.Clamp(t, 0f, 1f);
        return 1f - (1f - x) * (1f - x);
    }
}

public sealed class VLink
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public BookmarkKind Kind { get; set; }
    public string Url { get; set; } = "";
    public string Path { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Highlight { get; set; }
}

public sealed class VSub
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Dot { get; set; } = "neutral";
    public bool Collapsed { get; set; }
    public List<VLink> Links { get; set; } = new();
}

public sealed class VGroup
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public bool Collapsed { get; set; }
    public bool Flow { get; set; }
    public List<VLink> Links { get; set; } = new();
    public List<VSub> Subs { get; set; } = new();
}

public sealed class VGlyph
{
    public string Part { get; set; } = "";
    public string Id { get; set; } = "";
    public string GroupId { get; set; } = "";
    public string? SubgroupId { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int W { get; set; }
    public int H { get; set; }
    public int Index { get; set; }
    public string Text { get; set; } = "";
    public string? Detail { get; set; }
    public int Bottom => Y + H;
}

public sealed class VPage
{
    public List<VGlyph> Glyphs { get; set; } = new();
    public int ContentHeight { get; set; }
    public int Columns { get; set; } = 1;
}

public static class VirtualBoard
{
    public static VPage Compose(
        IReadOnlyList<VGroup> groups,
        int viewportWidth,
        int columnWidth,
        int gap,
        int pad,
        bool singleColumn,
        bool showAll,
        bool expandAll,
        string? query,
        int pillHeight,
        int rowGap = RowMetrics.DefaultGap)
    {
        var page = new VPage();
        var matched = Filter(groups, query);
        if (matched.Count == 0)
        {
            page.Glyphs.Add(new VGlyph
            {
                Part = groups.Count == 0 ? "empty" : "nomatch",
                X = 0,
                Y = 0,
                W = Math.Max(1, viewportWidth),
                H = 280
            });
            page.ContentHeight = ScrollMath.Extent(280);
            return page;
        }

        var width = Math.Max(160, columnWidth);
        var cols = singleColumn ? 1 : Masonry.ColumnCount(viewportWidth, width, gap, pad);
        page.Columns = cols;
        var inner = Math.Max(width, Math.Max(1, viewportWidth - pad * 2));
        var y = pad;
        var bottom = pad;
        var pending = new List<int>();
        void FlushColumns()
        {
            if (pending.Count == 0) return;
            var batch = pending.ToList();
            pending.Clear();
            bottom = PlaceColumns(page, matched, batch, width, gap, pad, singleColumn, viewportWidth, pillHeight, rowGap, expandAll, y);
            y = bottom + gap;
        }
        for (var i = 0; i < matched.Count; i++)
        {
            if (!matched[i].Flow)
            {
                pending.Add(i);
                continue;
            }
            FlushColumns();
            bottom = PlaceFlow(page, matched[i], pad, inner, width, gap, pillHeight, rowGap, expandAll || !matched[i].Collapsed, y);
            y = bottom + gap;
        }
        if (showAll) pending.Add(-1);
        FlushColumns();
        page.ContentHeight = ScrollMath.Extent(bottom);
        return page;
    }

    private static int PlaceColumns(
        VPage page,
        List<VGroup> groups,
        List<int> indexes,
        int width,
        int gap,
        int pad,
        bool singleColumn,
        int viewportWidth,
        int pillHeight,
        int rowGap,
        bool expandAll,
        int yOrigin)
    {
        var columns = new List<VGlyph>[indexes.Count];
        var heights = new int[indexes.Count];
        for (var i = 0; i < indexes.Count; i++)
        {
            if (indexes[i] < 0)
            {
                columns[i] = [new VGlyph { Part = "fresh", Text = "New group", W = width, H = 56 }];
                heights[i] = 56;
                continue;
            }
            var group = groups[indexes[i]];
            columns[i] = Column(group, width, pillHeight, rowGap, expandAll || !group.Collapsed);
            heights[i] = columns[i].Sum(g => g.H) + 8;
        }
        var slots = Masonry.Pack(heights, singleColumn ? width + pad * 2 : viewportWidth, width, gap, pad);
        var bottom = yOrigin;
        for (var index = 0; index < columns.Length; index++)
        {
            var slot = slots[index];
            var cursor = slot.Y + (yOrigin - pad);
            foreach (var glyph in columns[index])
            {
                glyph.X = slot.X;
                glyph.Y = cursor;
                glyph.W = width;
                page.Glyphs.Add(glyph);
                cursor += glyph.H;
            }
            bottom = Math.Max(bottom, cursor);
        }
        return bottom;
    }

    private static int PlaceFlow(VPage page, VGroup group, int pad, int inner, int tile, int gap, int pill, int rowGap, bool open, int top)
    {
        var header = new VGlyph
        {
            Part = "group",
            Id = group.Id,
            GroupId = group.Id,
            Text = group.Name,
            Detail = group.Color,
            X = pad,
            Y = top,
            W = inner,
            H = 34
        };
        page.Glyphs.Add(header);
        var cursor = top + header.H;
        if (!open && group.Collapsed) return cursor;
        cursor += 8;
        var pitch = RowMetrics.Pitch(pill, rowGap);
        cursor = PlaceWrap(page, group.Links, group.Id, null, pad, inner, tile, pitch, gap, cursor);
        foreach (var sub in group.Subs)
        {
            page.Glyphs.Add(new VGlyph
            {
                Part = "sub",
                Id = sub.Id,
                GroupId = group.Id,
                SubgroupId = sub.Id,
                Text = sub.Name,
                Detail = sub.Dot,
                X = pad,
                Y = cursor,
                W = inner,
                H = 26
            });
            cursor += 30;
            if (sub.Collapsed) continue;
            cursor = PlaceWrap(page, sub.Links, group.Id, sub.Id, pad, inner, tile, pitch, gap, cursor);
        }
        page.Glyphs.Add(new VGlyph
        {
            Part = "add",
            Id = group.Id,
            GroupId = group.Id,
            Text = "Add New",
            X = pad,
            Y = cursor,
            W = Math.Min(tile, inner),
            H = 28
        });
        return cursor + 28;
    }

    private static int PlaceWrap(VPage page, List<VLink> links, string groupId, string? subId, int pad, int inner, int tile, int pitch, int horizontalGap, int top)
    {
        if (links.Count == 0) return top;
        var cols = FlowLayout.Columns(inner, tile, horizontalGap);
        for (var i = 0; i < links.Count; i++)
        {
            var spot = FlowLayout.Tile(i, cols, tile, horizontalGap, pitch);
            var glyph = Link(links[i], groupId, subId, i, 0, 0, tile);
            glyph.X = pad + spot.X;
            glyph.Y = top + spot.Y;
            glyph.W = tile;
            glyph.H = pitch;
            page.Glyphs.Add(glyph);
        }
        return top + FlowLayout.BandHeight(links.Count, cols, pitch);
    }

    public static IReadOnlyList<VGlyph> Cull(IReadOnlyList<VGlyph> glyphs, int scrollY, int viewHeight, int overscan = 48)
    {
        var top = scrollY - overscan;
        var bottom = scrollY + Math.Max(1, viewHeight) + overscan;
        var visible = new List<VGlyph>();
        foreach (var glyph in glyphs)
        {
            if (glyph.Bottom >= top && glyph.Y <= bottom)
                visible.Add(glyph);
        }
        return visible;
    }

    public static VGlyph? Hit(IReadOnlyList<VGlyph> glyphs, int x, int y)
    {
        for (var i = glyphs.Count - 1; i >= 0; i--)
        {
            var glyph = glyphs[i];
            if (x >= glyph.X && x < glyph.X + glyph.W && y >= glyph.Y && y < glyph.Bottom)
                return glyph;
        }
        return null;
    }

    public static DropSite ResolveDrop(IReadOnlyList<VGlyph> glyphs, int x, int y)
    {
        var headers = glyphs.Where(g => g.Part == "group").ToList();
        var hit = Hit(glyphs, x, y);
        var column = hit;
        if (column == null)
        {
            column = headers.Where(g => x >= g.X && x < g.X + g.W)
                .OrderBy(g => Math.Abs(g.Y - y))
                .FirstOrDefault();
        }
        if (column == null && headers.Count > 0)
            column = headers.OrderBy(g => Math.Abs(g.X + g.W / 2 - x)).First();

        var groupId = column == null ? null : column.Part == "group" ? column.Id : column.GroupId;
        string? subgroup = null;
        var bookmarkIndex = int.MaxValue;
        if (hit?.Part == "link")
        {
            subgroup = hit.SubgroupId;
            bookmarkIndex = y > hit.Y + hit.H / 2 ? hit.Index + 1 : hit.Index;
        }
        else if (hit?.Part == "sub")
        {
            subgroup = hit.Id;
            bookmarkIndex = int.MaxValue;
        }

        var groupIndex = headers.Count;
        if (!string.IsNullOrEmpty(groupId))
        {
            var at = headers.FindIndex(g => g.Id == groupId);
            if (at >= 0)
            {
                var header = headers[at];
                groupIndex = header.W > 480
                    ? (y > header.Y + header.H / 2 ? at + 1 : at)
                    : (x > header.X + header.W / 2 ? at + 1 : at);
            }
        }
        return new DropSite(groupId, subgroup, bookmarkIndex, groupIndex);
    }

    public static DropMark? DropMarker(IReadOnlyList<VGlyph> glyphs, int x, int y)
    {
        var site = ResolveDrop(glyphs, x, y);
        if (string.IsNullOrEmpty(site.GroupId)) return null;
        var column = glyphs.Where(g => g.GroupId == site.GroupId || (g.Part == "group" && g.Id == site.GroupId)).ToList();
        if (column.Count == 0) return null;
        var left = column.Min(g => g.X);
        var width = column.Max(g => g.W);
        var hit = Hit(glyphs, x, y);
        var lineY = hit?.Part == "link" ? (y > hit.Y + hit.H / 2 ? hit.Bottom : hit.Y) : y;
        return new DropMark(left + 8, lineY, Math.Max(20, width - 16));
    }

    private static List<VGroup> Filter(IReadOnlyList<VGroup> groups, string? query)
    {
        var q = (query ?? "").Trim();
        if (q.Length == 0) return groups.ToList();
        var list = new List<VGroup>();
        foreach (var group in groups)
        {
            var copy = new VGroup { Id = group.Id, Name = group.Name, Color = group.Color, Collapsed = group.Collapsed, Flow = group.Flow };
            var named = group.Name.Contains(q, StringComparison.OrdinalIgnoreCase);
            if (named) copy.Links.AddRange(group.Links);
            else copy.Links.AddRange(group.Links.Where(link => Matches(link, q)));
            foreach (var sub in group.Subs)
            {
                var subNamed = named || sub.Name.Contains(q, StringComparison.OrdinalIgnoreCase);
                var links = subNamed ? sub.Links : sub.Links.Where(link => Matches(link, q)).ToList();
                if (!subNamed && links.Count == 0) continue;
                copy.Subs.Add(new VSub { Id = sub.Id, Name = sub.Name, Dot = sub.Dot, Collapsed = sub.Collapsed, Links = links.ToList() });
            }
            if (named || copy.Links.Count > 0 || copy.Subs.Count > 0)
                list.Add(copy);
        }
        return list;
    }

    private static bool Matches(VLink link, string query) =>
        link.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
        || link.Url.Contains(query, StringComparison.OrdinalIgnoreCase)
        || link.Path.Contains(query, StringComparison.OrdinalIgnoreCase)
        || link.Email.Contains(query, StringComparison.OrdinalIgnoreCase);

    private static List<VGlyph> Column(VGroup group, int width, int pill, int rowGap, bool open)
    {
        var list = new List<VGlyph>
        {
            new() { Part = "group", Id = group.Id, GroupId = group.Id, Text = group.Name, Detail = group.Color, H = 34, W = width }
        };
        if (!open && group.Collapsed)
            return list;
        var index = 0;
        foreach (var link in group.Links)
        {
            list.Add(Link(link, group.Id, null, index++, pill, rowGap, width));
        }
        foreach (var sub in group.Subs)
        {
            list.Add(new VGlyph
            {
                Part = "sub",
                Id = sub.Id,
                GroupId = group.Id,
                SubgroupId = sub.Id,
                Text = sub.Name,
                Detail = sub.Dot,
                H = 26,
                W = width
            });
            if (sub.Collapsed) continue;
            var subIndex = 0;
            foreach (var link in sub.Links)
                list.Add(Link(link, group.Id, sub.Id, subIndex++, pill, rowGap, width));
        }
        list.Add(new VGlyph { Part = "add", Id = group.Id, GroupId = group.Id, Text = "Add New", H = 28, W = width });
        return list;
    }

    private static VGlyph Link(VLink link, string groupId, string? subId, int index, int pill, int rowGap, int width) => new()
    {
        Part = "link",
        Id = link.Id,
        GroupId = groupId,
        SubgroupId = subId,
        Text = link.Title,
        Detail = link.Highlight,
        Index = index,
        H = RowMetrics.Pitch(pill, rowGap),
        W = width
    };
}

public static class SideNav
{
    public sealed class Row
    {
        public string Part { get; set; } = "";
        public string Id { get; set; } = "";
        public string Text { get; set; } = "";
        public int Y { get; set; }
        public int H { get; set; } = 34;
        public bool Active { get; set; }
        public string Color { get; set; } = "";
        public bool Collapsed { get; set; }
    }

    public static IReadOnlyList<Row> Compose(IReadOnlyList<(string Id, string Name)> spaces, string activeSpace, IReadOnlyList<(string Id, string Name, string Color, bool Collapsed)> groups, string? selectedGroup)
    {
        var rows = new List<Row>();
        var y = 16;
        rows.Add(new Row { Part = "label", Text = "Spaces", Y = y, H = 22 });
        y += 24;
        foreach (var space in spaces)
        {
            rows.Add(new Row { Part = "space", Id = space.Id, Text = space.Name, Y = y, Active = space.Id == activeSpace });
            y += 36;
        }
        y += 8;
        rows.Add(new Row { Part = "label", Text = "Groups", Y = y, H = 22 });
        y += 24;
        rows.Add(new Row { Part = "all", Text = "All groups", Y = y, Active = string.IsNullOrEmpty(selectedGroup) });
        y += 36;
        foreach (var group in groups)
        {
            rows.Add(new Row { Part = "group", Id = group.Id, Text = group.Name, Y = y, Active = group.Id == selectedGroup, Color = group.Color, Collapsed = group.Collapsed });
            y += 36;
        }
        rows.Add(new Row { Part = "add", Text = "New group", Y = y + 6 });
        return rows;
    }

    public static int Height(IReadOnlyList<Row> rows) =>
        rows.Count == 0 ? 0 : ScrollMath.Extent(rows.Max(row => row.Y + row.H));

    public static IReadOnlyList<Row> Cull(IReadOnlyList<Row> rows, int scrollY, int viewHeight)
    {
        var top = scrollY - 20;
        var bottom = scrollY + viewHeight + 20;
        return rows.Where(row => row.Y + row.H >= top && row.Y <= bottom).ToList();
    }
}
