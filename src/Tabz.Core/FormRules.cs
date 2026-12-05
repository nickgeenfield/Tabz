namespace Tabz;

public readonly record struct AccentRgb(byte R, byte G, byte B)
{
    public static AccentRgb Fallback { get; } = new(0x00, 0x78, 0xD4);

    public static AccentRgb Mix(AccentRgb from, AccentRgb toward, float amount)
    {
        var t = Math.Clamp(amount, 0f, 1f);
        byte Channel(byte a, byte b) => (byte)Math.Round(a + (b - a) * t);
        return new AccentRgb(Channel(from.R, toward.R), Channel(from.G, toward.G), Channel(from.B, toward.B));
    }
}

/// <summary>
/// Windows accent colour. The registry stores it as 0xAABBGGRR.
/// DwmGetColorizationColor returns 0xAARRGGBB. A missing or black value uses #0078D4.
/// </summary>
public static class WindowsAccent
{
    public static AccentRgb FromRegistry(int dword)
    {
        var r = (byte)(dword & 0xFF);
        var g = (byte)((dword >> 8) & 0xFF);
        var b = (byte)((dword >> 16) & 0xFF);
        if (r == 0 && g == 0 && b == 0) return AccentRgb.Fallback;
        return new AccentRgb(r, g, b);
    }

    public static AccentRgb FromColorization(uint color)
    {
        var r = (byte)((color >> 16) & 0xFF);
        var g = (byte)((color >> 8) & 0xFF);
        var b = (byte)(color & 0xFF);
        if (r == 0 && g == 0 && b == 0) return AccentRgb.Fallback;
        return new AccentRgb(r, g, b);
    }

    public static AccentRgb Resolve(int? registryDword, uint? colorization)
    {
        if (registryDword is int raw)
        {
            var parsed = FromRegistry(raw);
            if (parsed != AccentRgb.Fallback || (raw & 0x00FFFFFF) == 0x00D47800)
                return parsed;
        }
        if (colorization is uint packed)
            return FromColorization(packed);
        return AccentRgb.Fallback;
    }
}

public static class AccentChrome
{
    public const float HoverMix = 0.10f;
    public const float PressedMix = 0.18f;

    public static AccentRgb Fill(bool dark) => dark ? new(0x22, 0x24, 0x2A) : new(0xFF, 0xFF, 0xFF);

    public static AccentRgb Text(bool dark) => dark ? new(0xDC, 0xE0, 0xE6) : new(0x37, 0x3C, 0x44);

    public static AccentRgb Face(bool dark, bool hover, bool pressed, AccentRgb accent)
    {
        var fill = Fill(dark);
        if (pressed) return AccentRgb.Mix(fill, accent, PressedMix);
        if (hover) return AccentRgb.Mix(fill, accent, HoverMix);
        return fill;
    }
}

public static class BookmarkCues
{
    public static string Title(BookmarkKind kind) => kind switch
    {
        BookmarkKind.File => "Holiday photo",
        BookmarkKind.Folder => "Projects folder",
        BookmarkKind.Email => "Email Mum",
        _ => "Gmail"
    };

    public static string Address(BookmarkKind kind) => kind switch
    {
        BookmarkKind.File => @"C:\Pictures\holiday.jpg",
        BookmarkKind.Folder => @"C:\Projects",
        BookmarkKind.Email => "name@example.com",
        _ => "https://mail.google.com"
    };
}

public readonly record struct TitleDecision(bool Replace, string Title);

public static class TitleFill
{
    public static bool ShouldReplace(string? currentTitle, string? lastAuto)
    {
        var title = (currentTitle ?? "").Trim();
        if (title.Length == 0) return true;
        return lastAuto != null && string.Equals(title, lastAuto, StringComparison.Ordinal);
    }

    public static BookmarkKind KindForPath(BookmarkKind selected, string? path)
    {
        if (selected == BookmarkKind.Folder) return BookmarkKind.Folder;
        if (selected != BookmarkKind.File) return selected;
        var value = (path ?? "").Trim().Trim('"');
        if (value.EndsWith('\\') || value.EndsWith('/')) return BookmarkKind.Folder;
        return BookmarkKind.File;
    }

    public static string? FromPath(string? path, BookmarkKind kind)
    {
        var value = (path ?? "").Trim().Trim('"').Trim();
        if (value.Length == 0) return null;
        var leaf = Leaf(value);
        if (leaf == null) return null;
        if (kind == BookmarkKind.Folder) return leaf;
        return WithoutExtension(leaf);
    }

    public static TitleDecision Decide(string? current, string? lastAuto, string? path, BookmarkKind kind)
    {
        var title = (current ?? "").Trim();
        if (kind is not (BookmarkKind.File or BookmarkKind.Folder))
            return new TitleDecision(false, title);
        if (!ShouldReplace(title, lastAuto))
            return new TitleDecision(false, title);
        return new TitleDecision(true, FromPath(path, kind) ?? "");
    }

    private static string? Leaf(string path)
    {
        var trimmed = path.TrimEnd('\\', '/');
        if (trimmed.Length == 0) return null;
        var cut = Math.Max(trimmed.LastIndexOf('\\'), trimmed.LastIndexOf('/'));
        var name = cut >= 0 ? trimmed[(cut + 1)..] : trimmed;
        return name.Length == 0 ? null : name;
    }

    private static string WithoutExtension(string fileName)
    {
        var dot = fileName.LastIndexOf('.');
        if (dot <= 0) return fileName;
        var bare = fileName[..dot].Trim();
        return bare.Length == 0 ? fileName : bare;
    }
}

public static class SettingsScroll
{
    public static int ContentWidth(int clientWidth, int margin, int verticalBarWidth, bool verticalBarVisible)
    {
        var inner = Math.Max(0, clientWidth);
        if (!verticalBarVisible)
            inner = Math.Max(0, inner - Math.Max(0, verticalBarWidth));
        return Math.Max(0, inner - Math.Max(0, margin) * 2);
    }

    public static bool NeedsHorizontalBar(int childRight, int clientWidth) => childRight > clientWidth;
}
