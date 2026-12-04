namespace Tabz;

public readonly record struct ModeSegmentPlan(string Id, Box Bounds, bool Active, float Opacity);

public sealed class ModeTrayPlan
{
    public Box Tray { get; init; }
    public List<ModeSegmentPlan> Segments { get; init; } = new();
    public List<Box> ActivePills { get; init; } = new();
    public string TrayFill { get; init; } = "";
    public string TrayBorder { get; init; } = "";
    public string ActiveFill { get; init; } = "";
    public string ActiveBorder { get; init; } = "";
    public int ShadowAlpha { get; init; }
    public float ActiveBorderWidth { get; init; }
    public bool OwnerDrawn { get; init; } = true;
}

public static class ModeTrayLayout
{
    public const int Segment = 32;
    public const int Gap = 2;
    public const int Pad = 6;
    public static readonly string[] Order = ["view", "edit", "reorder", "select", "flow", "lock"];

    public static string ModeId(WorkMode mode) => mode switch
    {
        WorkMode.Edit => "edit",
        WorkMode.Reorder => "reorder",
        WorkMode.Bulk => "select",
        _ => "view"
    };

    public static ModeTrayPlan Compose(bool dark, WorkMode mode, bool locked, bool flow = false)
    {
        var segments = new List<ModeSegmentPlan>();
        var pills = new List<Box>();
        var selected = ModeId(mode);
        for (var i = 0; i < Order.Length; i++)
        {
            var id = Order[i];
            var active = id == "lock" ? locked : id == "flow" ? flow : id == selected;
            var bounds = new Box(Pad + i * (Segment + Gap), Pad, Segment, Segment);
            segments.Add(new ModeSegmentPlan(id, bounds, active, active ? 1f : ModeChrome.InactiveOpacity));
            if (active)
                pills.Add(new Box(bounds.X + 1, bounds.Y + 1, bounds.Width - 2, bounds.Height - 2));
        }
        return new ModeTrayPlan
        {
            Tray = new Box(0, 0, Pad * 2 + Order.Length * Segment + (Order.Length - 1) * Gap, Pad * 2 + Segment),
            Segments = segments,
            ActivePills = pills,
            TrayFill = dark ? ModeChrome.DarkTray : ModeChrome.LightTray,
            TrayBorder = dark ? ModeChrome.DarkTrayBorder : ModeChrome.LightTrayBorder,
            ActiveFill = dark ? ModeChrome.DarkActive : ModeChrome.LightActive,
            ActiveBorder = dark ? ModeChrome.DarkActiveBorder : ModeChrome.LightActiveBorder,
            ShadowAlpha = ModeChrome.ShadowAlpha,
            ActiveBorderWidth = ModeChrome.ActiveBorderWidth,
            OwnerDrawn = true
        };
    }

    public static string? Hit(ModeTrayPlan plan, int x, int y)
    {
        foreach (var segment in plan.Segments)
        {
            var box = segment.Bounds;
            if (x >= box.Left && x < box.Right && y >= box.Top && y < box.Bottom)
                return segment.Id;
        }
        return null;
    }

    public static bool NeedsRepaint(WorkMode beforeMode, bool beforeLock, WorkMode afterMode, bool afterLock, bool beforeFlow = false, bool afterFlow = false) =>
        beforeMode != afterMode || beforeLock != afterLock || beforeFlow != afterFlow;
}

public readonly record struct SpaceChipPlan(string Id, Box Bounds, bool Active, bool DropTarget);

public sealed class SpaceBarPlan
{
    public Box Tray { get; init; }
    public Box Plus { get; init; }
    public int ContentWidth { get; init; }
    public List<SpaceChipPlan> Chips { get; init; } = new();
    public string TrayFill { get; init; } = "";
    public string TrayBorder { get; init; } = "";
    public string ActiveFill { get; init; } = "";
    public string ActiveBorder { get; init; } = "";
    public int ShadowAlpha { get; init; }
    public float ActiveBorderWidth { get; init; }
}

public static class SpaceBarLayout
{
    public static SpaceBarPlan Compose(IReadOnlyList<(string Id, int TextWidth, bool Active)> spaces, bool dark, string? dropId)
    {
        var chips = new List<SpaceChipPlan>();
        var x = 8;
        foreach (var space in spaces)
        {
            var width = Math.Max(48, space.TextWidth + 22);
            chips.Add(new SpaceChipPlan(space.Id, new Box(x, 5, width, 30), space.Active, space.Id == dropId));
            x += width + 4;
        }
        var tray = new Box(0, 0, Math.Max(24, x + 4), 40);
        var plus = new Box(tray.Right + 8, 5, 30, 30);
        return new SpaceBarPlan
        {
            Tray = tray,
            Plus = plus,
            ContentWidth = plus.Right + 8,
            Chips = chips,
            TrayFill = dark ? ModeChrome.DarkTray : ModeChrome.LightTray,
            TrayBorder = dark ? ModeChrome.DarkTrayBorder : ModeChrome.LightTrayBorder,
            ActiveFill = dark ? ModeChrome.DarkActive : ModeChrome.LightActive,
            ActiveBorder = dark ? ModeChrome.DarkActiveBorder : ModeChrome.LightActiveBorder,
            ShadowAlpha = ModeChrome.ShadowAlpha,
            ActiveBorderWidth = ModeChrome.ActiveBorderWidth
        };
    }

    public static string? Hit(SpaceBarPlan plan, int x, int y)
    {
        foreach (var chip in plan.Chips)
        {
            var box = chip.Bounds;
            if (x >= box.Left && x < box.Right && y >= box.Top && y < box.Bottom)
                return chip.Id;
        }
        return null;
    }
}

public static class SidebarCue
{
    public static bool DrawDropLine(bool pointerOverSidebar, bool boardDragging) =>
        pointerOverSidebar && !boardDragging;
}

public static class ImportNames
{
    public const string BarGroup = "Bookmarks bar";

    public static string Suggest(string? path)
    {
        var name = Path.GetFileNameWithoutExtension(path ?? "");
        if (name.Contains("chrome", StringComparison.OrdinalIgnoreCase)) return "Chrome Import";
        if (name.Contains("edge", StringComparison.OrdinalIgnoreCase)) return "Edge Import";
        if (name.Contains("firefox", StringComparison.OrdinalIgnoreCase) || name.Contains("mozilla", StringComparison.OrdinalIgnoreCase))
            return "Firefox Import";
        if (string.IsNullOrWhiteSpace(name)) return "Imported";
        return name.Length > 60 ? name[..60] : name;
    }
}
