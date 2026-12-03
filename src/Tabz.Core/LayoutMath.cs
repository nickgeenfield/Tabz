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
