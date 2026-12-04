namespace Tabz;

public enum BookmarkKind
{
    Web,
    File,
    Folder,
    Email
}

public enum ThemeMode
{
    Light,
    Dark,
    System
}

public enum Density
{
    Compact,
    Default,
    Comfortable
}

public enum CornerStyle
{
    Rounded,
    Square
}

public enum BackgroundStyle
{
    Solid,
    SubtleGradient,
    Stripes,
    Dots
}

public enum ImageFit
{
    Cover,
    Fill,
    Center,
    Tile
}

public enum GroupTitleStyle
{
    Clean,
    Underlined
}

public enum GroupSurfaceStyle
{
    Clear,
    Separated
}

public enum ColumnLayout
{
    Fixed,
    Spread
}

public enum IconMode
{
    Favicons,
    Glyphs
}

public enum DesktopLayout
{
    Main,
    Sidebar
}

public sealed class Bookmark
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public BookmarkKind Kind { get; set; } = BookmarkKind.Web;
    public string Url { get; set; } = "";
    public string Path { get; set; } = "";
    public string EmailTo { get; set; } = "";
    public string EmailSubject { get; set; } = "";
    public string EmailBody { get; set; } = "";
    public string? Highlight { get; set; }
    public bool ShowCopyButton { get; set; }

    public Bookmark Copy() => new()
    {
        Id = Id,
        Title = Title,
        Kind = Kind,
        Url = Url,
        Path = Path,
        EmailTo = EmailTo,
        EmailSubject = EmailSubject,
        EmailBody = EmailBody,
        Highlight = Highlight,
        ShowCopyButton = ShowCopyButton
    };
}

public sealed class Subgroup
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string DotColor { get; set; } = "neutral";
    public bool Collapsed { get; set; }
    public List<Bookmark> Bookmarks { get; set; } = new();
}

public sealed class Group
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public bool Collapsed { get; set; }
    public bool Flow { get; set; }
    public bool HoldColumn { get; set; }
    public List<Bookmark> Bookmarks { get; set; } = new();
    public List<Subgroup> Subgroups { get; set; } = new();
}

public sealed class Space
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsMain { get; set; }
    public bool Folded { get; set; }
    public bool Flow { get; set; }
    public bool? OwnBackground { get; set; }
    public BackgroundStyle Background { get; set; } = BackgroundStyle.Solid;
    public string? BackgroundPreset { get; set; }
    public string? GradientPreset { get; set; }
    public string? BackgroundImagePath { get; set; }
    public ImageFit ImageFit { get; set; } = ImageFit.Cover;
    public List<Group> Groups { get; set; } = new();
}

public sealed class AppearanceSettings
{
    public ThemeMode Theme { get; set; } = ThemeMode.System;
    public string FontId { get; set; } = FontChoices.DefaultId;
    public Density Density { get; set; } = Density.Default;
    public CornerStyle Corners { get; set; } = CornerStyle.Rounded;
    public BackgroundStyle Background { get; set; } = BackgroundStyle.Solid;
    public GroupTitleStyle TitleStyle { get; set; } = GroupTitleStyle.Clean;
    public GroupSurfaceStyle Surface { get; set; } = GroupSurfaceStyle.Clear;
    public ColumnLayout Columns { get; set; } = ColumnLayout.Fixed;
    public int ColumnCount { get; set; } = 5;
    public int FixedColumnWidth { get; set; } = 208;
    public int ColumnGap { get; set; } = 16;
    public int RowGap { get; set; } = RowMetrics.DefaultGap;
    public string? BackgroundPreset { get; set; }
    public string? GradientPreset { get; set; }
    public string? BackgroundImagePath { get; set; }
    public ImageFit ImageFit { get; set; } = ImageFit.Cover;
    public IconMode Icons { get; set; } = IconMode.Favicons;
    public bool ShowCopyButtons { get; set; }
    public bool ReducedMotion { get; set; }
    public bool Monochrome { get; set; }
    public bool Animations { get; set; } = true;

    public static AppearanceSettings CreateDefault() => new();

    public AppearanceSettings Copy() => new()
    {
        Theme = Theme,
        FontId = FontId,
        Density = Density,
        Corners = Corners,
        Background = Background,
        TitleStyle = TitleStyle,
        Surface = Surface,
        Columns = Columns,
        ColumnCount = ColumnCount,
        FixedColumnWidth = FixedColumnWidth,
        ColumnGap = ColumnGap,
        RowGap = RowGap,
        BackgroundPreset = BackgroundPreset,
        GradientPreset = GradientPreset,
        BackgroundImagePath = BackgroundImagePath,
        ImageFit = ImageFit,
        Icons = Icons,
        ShowCopyButtons = ShowCopyButtons,
        ReducedMotion = ReducedMotion,
        Monochrome = Monochrome,
        Animations = Animations
    };
}

public sealed class AppSettings
{
    public string? DataFilePath { get; set; }
    public bool DropboxBackupEnabled { get; set; }
    public string? DropboxBackupFolder { get; set; }
    public DesktopLayout Layout { get; set; } = DesktopLayout.Main;
    public bool SearchAllSpaces { get; set; }
    public bool MinimizeToTray { get; set; }
    public int? WindowX { get; set; }
    public int? WindowY { get; set; }
    public int WindowWidth { get; set; } = 1280;
    public int WindowHeight { get; set; } = 840;
    public bool WindowMaximized { get; set; }

    public AppSettings Copy() => new()
    {
        DataFilePath = DataFilePath,
        DropboxBackupEnabled = DropboxBackupEnabled,
        DropboxBackupFolder = DropboxBackupFolder,
        Layout = Layout,
        SearchAllSpaces = SearchAllSpaces,
        MinimizeToTray = MinimizeToTray,
        WindowX = WindowX,
        WindowY = WindowY,
        WindowWidth = WindowWidth,
        WindowHeight = WindowHeight,
        WindowMaximized = WindowMaximized
    };
}

public sealed class TabzDocument
{
    public int Version { get; set; } = DocumentJson.CurrentVersion;
    public string ActiveSpaceId { get; set; } = "";
    public bool HasCompletedFirstRun { get; set; }
    public AppearanceSettings Appearance { get; set; } = AppearanceSettings.CreateDefault();
    public AppSettings Settings { get; set; } = new();
    public List<Space> Spaces { get; set; } = new();

    public static TabzDocument CreateNew()
    {
        var main = new Space
        {
            Id = Ids.New(),
            Name = "Main",
            IsMain = true
        };
        return new TabzDocument
        {
            Version = DocumentJson.CurrentVersion,
            ActiveSpaceId = main.Id,
            Spaces = new List<Space> { main }
        };
    }
}

public static class Ids
{
    public static string New() => Guid.NewGuid().ToString("N");
}

public readonly record struct OpResult(bool Ok, string? Error, bool Silent)
{
    public static OpResult Done() => new(true, null, false);
    public static OpResult Nope() => new(false, null, true);
    public static OpResult Fail(string error) => new(false, error, false);
}
