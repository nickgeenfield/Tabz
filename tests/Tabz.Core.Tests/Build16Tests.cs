namespace Tabz.Tests;

public class Build16Tests
{
    [Theory]
    [InlineData(@"C:\Pictures\holiday.jpg", ".jpg")]
    [InlineData(@"C:\Pictures\shot.PNG", ".png")]
    [InlineData(@"D:\Docs\Report.DOCX", ".docx")]
    [InlineData(@"D:\Sheets\Budget.xlsx", ".xlsx")]
    [InlineData(@"E:\Files\manual.pdf", ".pdf")]
    [InlineData(@"C:\Notes\readme", "")]
    [InlineData(@"C:\Archives\bundle.tar.gz", ".gz")]
    [InlineData("\"C:\\Pictures\\holiday.jpg\"", ".jpg")]
    public void File_extension_comes_from_the_leaf_name(string path, string extension)
    {
        Assert.Equal(extension, ShellIconRules.Extension(path));
    }

    [Fact]
    public void Shell_icons_are_cached_per_extension_and_size()
    {
        Assert.Equal(".jpg:16", ShellIconRules.CacheKey(BookmarkKind.File, @"C:\Pictures\a.jpg", 16));
        Assert.Equal(".jpg:16", ShellIconRules.CacheKey(BookmarkKind.File, @"D:\Other\b.JPG", 16));
        Assert.Equal(".jpg:32", ShellIconRules.CacheKey(BookmarkKind.File, @"C:\Pictures\a.jpg", 32));
        Assert.Equal(".pdf:24", ShellIconRules.CacheKey(BookmarkKind.File, @"E:\manual.pdf", 24));
        Assert.Equal("file:16", ShellIconRules.CacheKey(BookmarkKind.File, @"C:\Notes\readme", 16));
        Assert.Equal("folder:16", ShellIconRules.CacheKey(BookmarkKind.Folder, @"C:\Projects", 16));
        Assert.Equal("folder:32", ShellIconRules.CacheKey(BookmarkKind.Folder, @"D:\Other", 32));
        Assert.Equal("", ShellIconRules.CacheKey(BookmarkKind.Web, "https://example.com", 16));
        Assert.Equal("", ShellIconRules.CacheKey(BookmarkKind.Email, "mum@example.com", 16));
    }

    [Fact]
    public void Web_and_email_keep_their_own_icons()
    {
        Assert.True(ShellIconRules.UsesShellIcon(BookmarkKind.File));
        Assert.True(ShellIconRules.UsesShellIcon(BookmarkKind.Folder));
        Assert.False(ShellIconRules.UsesShellIcon(BookmarkKind.Web));
        Assert.False(ShellIconRules.UsesShellIcon(BookmarkKind.Email));
        Assert.Equal("file", BookmarkIcons.Glyph(BookmarkKind.File));
        Assert.Equal("folder", BookmarkIcons.Glyph(BookmarkKind.Folder));
        Assert.Equal("email", BookmarkIcons.Glyph(BookmarkKind.Email));
    }

    [Fact]
    public void Missing_shell_icon_uses_the_generic_glyph_path()
    {
        Assert.Equal(@"C:\file.docx", ShellIconRules.ProbePath(BookmarkKind.File, @"C:\Docs\Report.docx"));
        Assert.Equal(@"C:\file", ShellIconRules.ProbePath(BookmarkKind.File, @"C:\Docs\readme"));
        Assert.Equal(@"C:\Folder", ShellIconRules.ProbePath(BookmarkKind.Folder, @"C:\Projects"));
        Assert.Equal(0x80u, ShellIconRules.FileAttributes(BookmarkKind.File));
        Assert.Equal(0x10u, ShellIconRules.FileAttributes(BookmarkKind.Folder));
        Assert.False(ShellIconRules.UsesShellIcon(BookmarkKind.Web));
    }

    [Theory]
    [InlineData(16, 1)]
    [InlineData(24, 0)]
    [InlineData(32, 0)]
    [InlineData(48, 2)]
    [InlineData(64, 4)]
    public void Icon_list_follows_the_pixel_size(int pixels, int list)
    {
        Assert.Equal(list, ShellIconRules.ImageList(pixels));
    }

    [Fact]
    public void Device_pixels_follow_the_current_dpi()
    {
        Assert.Equal(16, ShellIconRules.DevicePixels(16, 96));
        Assert.Equal(24, ShellIconRules.DevicePixels(16, 144));
        Assert.Equal(32, ShellIconRules.DevicePixels(16, 192));
    }
}
