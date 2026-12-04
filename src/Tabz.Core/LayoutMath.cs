namespace Tabz;

public static class FocusGuard
{
    public static bool CanActivate(bool exists, bool visible, bool enabled, bool canFocus) =>
        exists && visible && enabled && canFocus;
}

public static class ToastTiming
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(2);

    public static bool ShouldHide(TimeSpan elapsed, bool clicked) =>
        clicked || elapsed >= Lifetime;
}

public static class ScrollMath
{
    public const int BottomPadding = 80;

    public static int Extent(int bottomMostY) => Math.Max(0, bottomMostY) + BottomPadding;

    public static int Max(int contentExtent, int viewportHeight) =>
        Math.Max(0, contentExtent - Math.Max(0, viewportHeight));

    public static int Move(int offset, int wheelDelta, int maxScroll)
    {
        var limit = Math.Max(0, maxScroll);
        var next = offset - wheelDelta;
        if (next < 0) return 0;
        if (next > limit) return limit;
        return next;
    }
}

public readonly record struct MasonrySlot(int X, int Column, int Y = 0);

public static class Masonry
{
    public const int VerticalGap = 18;

    public static int ColumnCount(int viewportWidth, int columnWidth, int gap, int pad)
    {
        var width = Math.Max(1, columnWidth);
        var spacing = Math.Max(0, gap);
        var available = Math.Max(0, viewportWidth - Math.Max(0, pad) * 2);
        var cols = Math.Max(1, (available + spacing) / (width + spacing));
        while (cols > 1 && pad * 2 + cols * width + (cols - 1) * spacing > viewportWidth)
            cols--;
        return cols;
    }

    public static IReadOnlyList<MasonrySlot> Place(int count, int viewportWidth, int columnWidth, int gap, int pad)
    {
        var cols = ColumnCount(viewportWidth, columnWidth, gap, pad);
        var slots = new MasonrySlot[Math.Max(0, count)];
        for (var i = 0; i < slots.Length; i++)
        {
            var column = i % cols;
            slots[i] = new MasonrySlot(pad + column * (columnWidth + gap), column);
        }
        return slots;
    }

    public static IReadOnlyList<MasonrySlot> Pack(IReadOnlyList<int> heights, int viewportWidth, int columnWidth, int gap, int pad, int verticalGap = VerticalGap)
    {
        var cols = ColumnCount(viewportWidth, columnWidth, gap, pad);
        var tops = new int[cols];
        var slots = new MasonrySlot[heights.Count];
        var vertical = Math.Max(0, verticalGap);
        for (var i = 0; i < heights.Count; i++)
        {
            var column = 0;
            var best = tops[0];
            for (var c = 1; c < cols; c++)
            {
                if (tops[c] < best)
                {
                    best = tops[c];
                    column = c;
                }
            }
            var y = pad + tops[column];
            var x = pad + column * (columnWidth + gap);
            slots[i] = new MasonrySlot(x, column, y);
            tops[column] += Math.Max(0, heights[i]) + vertical;
        }
        return slots;
    }
}

public enum DialogField
{
    Website,
    File,
    Email
}

public readonly record struct Box(int X, int Y, int Width, int Height)
{
    public int Left => X;
    public int Top => Y;
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public bool Overlaps(Box other)
    {
        var left = Math.Max(Left, other.Left);
        var top = Math.Max(Top, other.Top);
        var right = Math.Min(Right, other.Right);
        var bottom = Math.Min(Bottom, other.Bottom);
        return right - left > 1 && bottom - top > 1;
    }
}

public readonly record struct HeaderChrome(Box Chevron, Box Dot, Box Title, bool ShowDot);

public static class GroupHeaderLayout
{
    public static bool ShowsDot(string? color)
    {
        var key = (color ?? "").Trim();
        return key.Length > 0
            && !key.Equals("neutral", StringComparison.OrdinalIgnoreCase)
            && !key.Equals("none", StringComparison.OrdinalIgnoreCase);
    }

    public static HeaderChrome Measure(float scale, int x, int y, int width, int height, bool showDot)
    {
        var factor = scale < 1f ? 1f : scale;
        int S(int value) => Math.Max(1, (int)Math.Round(value * factor));
        var chevronSize = S(14);
        var chevron = new Box(x, y + Math.Max(0, (height - chevronSize) / 2), chevronSize, chevronSize);
        var gap = S(6);
        var dot = new Box(chevron.Right + gap, y, 0, 0);
        var textLeft = chevron.Right + gap;
        if (showDot)
        {
            var diameter = S(9);
            dot = new Box(chevron.Right + gap, y + Math.Max(0, (height - diameter) / 2), diameter, diameter);
            textLeft = dot.Right + gap;
        }
        var title = new Box(textLeft, y, Math.Max(1, width - (textLeft - x)), Math.Max(1, height));
        return new HeaderChrome(chevron, dot, title, showDot);
    }

    public static bool Intersects(Box a, Box b)
    {
        if (a.Width <= 0 || a.Height <= 0 || b.Width <= 0 || b.Height <= 0) return false;
        return a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;
    }
}

public readonly record struct AboutChrome(Box Scroll, Box Card, Box Close);

public static class AboutPlacement
{
    public static AboutChrome Measure(float scale, int clientWidth, int clientHeight)
    {
        var factor = scale < 1f ? 1f : scale;
        int S(int value) => Math.Max(1, (int)Math.Round(value * factor));
        var margin = S(16);
        var cardW = S(268);
        var cardH = S(196);
        var card = new Box(Math.Max(margin, clientWidth - margin - cardW), margin, cardW, cardH);
        var closeW = S(100);
        var closeH = S(34);
        var scroll = new Box(0, 0, Math.Max(S(320), card.Left - S(12)), Math.Max(S(200), clientHeight));
        var close = new Box(Math.Max(margin, scroll.Right - margin - closeW), Math.Max(margin, clientHeight - margin - closeH), closeW, closeH);
        return new AboutChrome(scroll, card, close);
    }
}

public static class AboutCopy
{
    public const string Name = "Tabz";
    public const string Summary = "Portable desktop bookmark launchpad for Windows.";
    public const string Copyright = "© 2026 N E Greenfield";
    public const string VersionLine = "Version 1.1";
    public const string InformationalVersion = "1.1";
    public const string AssemblyVersion = "1.1.0.0";
}

public static class FlowLayout
{
    public static int Columns(int innerWidth, int tileWidth, int gap)
    {
        var width = Math.Max(1, tileWidth);
        var spacing = Math.Max(0, gap);
        var available = Math.Max(width, innerWidth);
        var cols = Math.Max(1, (available + spacing) / (width + spacing));
        while (cols > 1 && cols * width + (cols - 1) * spacing > available)
            cols--;
        return cols;
    }

    public static (int X, int Y) Tile(int index, int columns, int tileWidth, int tileHeight, int gap)
    {
        var cols = Math.Max(1, columns);
        var column = index % cols;
        var row = index / cols;
        return (column * (tileWidth + gap), row * (tileHeight + gap));
    }

    public static int BandHeight(int count, int columns, int tileHeight, int gap)
    {
        if (count <= 0) return 0;
        var cols = Math.Max(1, columns);
        var rows = (count + cols - 1) / cols;
        return rows * tileHeight + Math.Max(0, rows - 1) * gap;
    }
}

public static class FlowRules
{
    public static bool Shows(bool spaceFlow, bool groupFlow, bool holdColumn) =>
        groupFlow || (spaceFlow && !holdColumn);

    public static (bool Flow, bool HoldColumn) ToggleGroup(bool spaceFlow, bool groupFlow, bool holdColumn)
    {
        if (Shows(spaceFlow, groupFlow, holdColumn))
            return (false, spaceFlow);
        return (true, false);
    }
}

public static class SectionDefaults
{
    public static void Appearance(AppearanceSettings target)
    {
        var fresh = AppearanceSettings.CreateDefault();
        target.Theme = fresh.Theme;
        target.FontId = fresh.FontId;
    }

    public static void Bookmarks(AppearanceSettings target)
    {
        var fresh = AppearanceSettings.CreateDefault();
        target.Density = fresh.Density;
        target.Corners = fresh.Corners;
        target.Background = fresh.Background;
        target.BackgroundPreset = fresh.BackgroundPreset;
        target.GradientPreset = fresh.GradientPreset;
        target.BackgroundImagePath = fresh.BackgroundImagePath;
        target.ImageFit = fresh.ImageFit;
    }

    public static void Groups(AppearanceSettings target)
    {
        var fresh = AppearanceSettings.CreateDefault();
        target.TitleStyle = fresh.TitleStyle;
        target.Surface = fresh.Surface;
        target.Columns = fresh.Columns;
        target.ColumnCount = fresh.ColumnCount;
        target.FixedColumnWidth = fresh.FixedColumnWidth;
        target.ColumnGap = fresh.ColumnGap;
        target.Icons = fresh.Icons;
        target.ShowCopyButtons = fresh.ShowCopyButtons;
        target.ReducedMotion = fresh.ReducedMotion;
        target.Monochrome = fresh.Monochrome;
        target.Animations = fresh.Animations;
    }

    public static void Window(AppSettings target)
    {
        var fresh = new AppSettings();
        target.Layout = fresh.Layout;
        target.MinimizeToTray = fresh.MinimizeToTray;
        target.SearchAllSpaces = fresh.SearchAllSpaces;
    }

    public static void Backup(AppSettings target)
    {
        target.DropboxBackupEnabled = false;
        target.DropboxBackupFolder = null;
    }
}

public static class UpgradeBackup
{
    public const string ReleaseLabel = "1.1";

    public static string FileName(DateTime day) =>
        day.ToString("yyyy.MM.dd") + " tabz-data before v" + ReleaseLabel + ".json";

    public static string SaveOriginal(string dataPath, string original, DateTime localNow)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(dataPath)) ?? Directory.GetCurrentDirectory();
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, FileName(localNow));
        if (!File.Exists(path))
            File.WriteAllText(path, original);
        return path;
    }
}

public static class BookmarkIcons
{
    public static bool DrawFavicon(IconMode mode) => mode == IconMode.Favicons;

    public static bool FetchFavicon(IconMode mode, BookmarkKind kind) =>
        mode == IconMode.Favicons && kind == BookmarkKind.Web;

    public static string Glyph(BookmarkKind kind) => kind switch
    {
        BookmarkKind.File => "file",
        BookmarkKind.Folder => "folder",
        BookmarkKind.Email => "email",
        _ => "web"
    };
}

public readonly record struct DialogSlot(string Name, Box Bounds);

public static class BookmarkDialogLayout
{
    public static IReadOnlyList<DialogSlot> Measure(float scale, int clientWidth, DialogField field)
    {
        var factor = scale < 1f ? 1f : scale;
        int S(int value) => Math.Max(1, (int)Math.Round(value * factor));
        var pad = S(20);
        var width = Math.Max(S(280), clientWidth - pad * 2);
        var y = pad;
        var gap = S(8);
        var rows = new List<DialogSlot>();

        void Line(string name, int height, int x, int w)
        {
            rows.Add(new DialogSlot(name, new Box(x, y, Math.Max(1, w), Math.Max(1, height))));
        }

        void Full(string name, int height)
        {
            Line(name, height, pad, width);
            y += height + gap;
        }

        Full("subtitle", S(18));
        Full("segment", S(36));
        Full("addressLabel", S(20));
        if (field == DialogField.File)
        {
            var browse = S(112);
            var box = Math.Max(S(120), width - browse - gap);
            Line("address", S(40), pad, box);
            Line("browse", S(40), pad + box + gap, browse);
            y += S(40) + gap;
        }
        else
            Full("address", S(40));

        if (field == DialogField.Email)
        {
            Full("subject", S(40));
            Full("body", S(72));
        }
        Full("helper", S(18));

        Full("titleLabel", S(20));
        Full("title", S(40));
        Full("kindLabel", S(20));
        Line("kind", S(32), pad, Math.Min(width, S(240)));
        y += S(32) + gap;

        var swatch = S(22);
        var swatchGap = S(8);
        var colors = 9;
        var rowWidth = colors * swatch + (colors - 1) * swatchGap;
        var sx = pad;
        if (rowWidth > width)
        {
            swatch = Math.Max(S(16), (width - (colors - 1) * swatchGap) / colors);
            rowWidth = colors * swatch + (colors - 1) * swatchGap;
        }
        for (var i = 0; i < colors; i++)
        {
            Line("swatch" + i, swatch, sx, swatch);
            sx += swatch + swatchGap;
        }
        y += swatch + gap;

        Full("copy", S(28));
        Full("space", S(32));
        var plus = S(36);
        var fieldW = Math.Max(S(80), (width - plus * 2 - gap * 3) / 2);
        Line("group", S(32), pad, fieldW);
        Line("newGroup", S(32), pad + fieldW + gap, plus);
        Line("subgroup", S(32), pad + fieldW + gap + plus + gap, fieldW);
        Line("newSubgroup", S(32), pad + width - plus, plus);
        y += S(32) + gap;
        Full("highlight", S(36));
        Full("save", S(44));
        return rows;
    }

    public static bool HasOverlap(IReadOnlyList<DialogSlot> slots)
    {
        for (var i = 0; i < slots.Count; i++)
        {
            for (var j = i + 1; j < slots.Count; j++)
            {
                if (slots[i].Bounds.Overlaps(slots[j].Bounds)) return true;
            }
        }
        return false;
    }
}

public readonly record struct EmptySlot(string Name, Box Bounds);

public static class EmptySpaceLayout
{
    public static IReadOnlyList<EmptySlot> Measure(float scale, int width, int height)
    {
        var factor = scale < 1f ? 1f : scale;
        int S(int value) => Math.Max(1, (int)Math.Round(value * factor));
        var margin = S(32);
        var inner = Math.Max(S(80), width - margin * 2);
        var block = Math.Min(inner, S(560));
        var x = Math.Max(margin, (width - block) / 2);
        var stack = S(40) + S(16) + S(28) + S(28) + S(40);
        var y = Math.Max(margin, (Math.Max(height, stack + margin * 2) - stack) / 2);
        var heading = new Box(x, y, block, S(40));
        y = heading.Bottom + S(12);
        var subtitle = new Box(x, y, block, S(28));
        y = subtitle.Bottom + S(28);
        var buttonW = Math.Min(S(168), block);
        var gap = S(12);
        Box add;
        Box import;
        if (block < buttonW * 2 + gap)
        {
            add = new Box(x, y, block, S(40));
            import = new Box(x, add.Bottom + gap, block, S(40));
        }
        else
        {
            var row = buttonW * 2 + gap;
            var bx = x + Math.Max(0, (block - row) / 2);
            add = new Box(bx, y, buttonW, S(40));
            import = new Box(add.Right + gap, y, buttonW, S(40));
        }
        return new EmptySlot[]
        {
            new("heading", heading),
            new("subtitle", subtitle),
            new("add", add),
            new("import", import)
        };
    }

    public static bool HasOverlap(IReadOnlyList<EmptySlot> slots)
    {
        for (var i = 0; i < slots.Count; i++)
        {
            for (var j = i + 1; j < slots.Count; j++)
            {
                if (slots[i].Bounds.Overlaps(slots[j].Bounds)) return true;
            }
        }
        return false;
    }
}

public static class MoveDialogLayout
{
    public static IReadOnlyList<DialogSlot> Measure(float scale, int clientWidth, bool namingGroup)
    {
        var factor = scale < 1f ? 1f : scale;
        int S(int value) => Math.Max(1, (int)Math.Round(value * factor));
        var pad = S(16);
        var width = Math.Max(S(240), clientWidth - pad * 2);
        var y = pad;
        var gap = S(6);
        var rows = new List<DialogSlot>();
        void Full(string name, int height)
        {
            rows.Add(new DialogSlot(name, new Box(pad, y, width, height)));
            y += height + gap;
        }
        Full("spaceLabel", S(16));
        Full("space", S(32));
        Full("groupLabel", S(16));
        Full("group", S(32));
        if (namingGroup) Full("newGroup", S(36));
        Full("subLabel", S(16));
        Full("subgroup", S(32));
        var button = S(96);
        rows.Add(new DialogSlot("cancel", new Box(pad + width - button * 2 - gap, y + S(8), button, S(34))));
        rows.Add(new DialogSlot("move", new Box(pad + width - button, y + S(8), button, S(34))));
        return rows;
    }
}

public static class GroupDialogLayout
{
    public static IReadOnlyList<DialogSlot> Measure(float scale, int clientWidth)
    {
        var factor = scale < 1f ? 1f : scale;
        int S(int value) => Math.Max(1, (int)Math.Round(value * factor));
        var pad = S(20);
        var width = Math.Max(S(280), clientWidth - pad * 2);
        var y = pad;
        var gap = S(8);
        var rows = new List<DialogSlot>();
        void Full(string name, int height)
        {
            rows.Add(new DialogSlot(name, new Box(pad, y, width, height)));
            y += height + gap;
        }
        Full("subtitle", S(18));
        Full("spaceLabel", S(18));
        Full("space", S(36));
        Full("nameLabel", S(18));
        Full("name", S(40));
        Full("subLabel", S(18));
        Full("subgroup", S(40));
        Full("dots", S(28));
        Full("save", S(44));
        return rows;
    }
}

public static class SearchChrome
{
    public static int BoxWidth(int hintWidth, int iconWidth, int padding) =>
        Math.Max(280, iconWidth + padding * 3 + hintWidth + 120);

    public static bool HintFits(int boxWidth, int hintWidth, int iconWidth, int padding) =>
        hintWidth > 0 && boxWidth >= iconWidth + hintWidth + padding * 3;
}
