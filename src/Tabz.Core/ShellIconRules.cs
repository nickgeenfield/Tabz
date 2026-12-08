namespace Tabz;

/// <summary>
/// Which shell image list to ask for. 1 is 16px, 0 is 32px, 2 is 48px, 4 is 256px.
/// </summary>
public static class ShellIconRules
{
    public static bool UsesShellIcon(BookmarkKind kind) =>
        kind is BookmarkKind.File or BookmarkKind.Folder;

    public static string Extension(string? path)
    {
        var leaf = Leaf(path);
        if (leaf == null) return "";
        var dot = leaf.LastIndexOf('.');
        if (dot <= 0 || dot >= leaf.Length - 1) return "";
        return leaf[dot..].ToLowerInvariant();
    }

    public static string CacheKey(BookmarkKind kind, string? path, int pixels)
    {
        var size = pixels < 1 ? 16 : pixels;
        if (kind == BookmarkKind.Folder) return "folder:" + size;
        if (kind != BookmarkKind.File) return "";
        var ext = Extension(path);
        return (ext.Length == 0 ? "file" : ext) + ":" + size;
    }

    public static string ProbePath(BookmarkKind kind, string? path)
    {
        if (kind == BookmarkKind.Folder) return @"C:\Folder";
        var ext = Extension(path);
        return ext.Length == 0 ? @"C:\file" : @"C:\file" + ext;
    }

    public static uint FileAttributes(BookmarkKind kind) =>
        kind == BookmarkKind.Folder ? 0x10u : 0x80u;

    public static int ImageList(int pixels)
    {
        if (pixels <= 16) return 1;
        if (pixels <= 32) return 0;
        if (pixels <= 48) return 2;
        return 4;
    }

    public static int DevicePixels(int logical, int dpi)
    {
        var scale = dpi < 96 ? 1f : dpi / 96f;
        return Math.Max(1, (int)Math.Round(Math.Max(1, logical) * scale));
    }

    private static string? Leaf(string? path)
    {
        var value = (path ?? "").Trim().Trim('"').Trim();
        if (value.Length == 0) return null;
        var trimmed = value.TrimEnd('\\', '/');
        if (trimmed.Length == 0) return null;
        var cut = Math.Max(trimmed.LastIndexOf('\\'), trimmed.LastIndexOf('/'));
        var name = cut >= 0 ? trimmed[(cut + 1)..] : trimmed;
        return name.Length == 0 ? null : name;
    }
}
