namespace Tabz.Tests;

public class Build15Tests
{
    [Fact]
    public void Accent_falls_back_to_windows_blue_when_nothing_is_set()
    {
        var color = WindowsAccent.Resolve(null, null);
        Assert.Equal(AccentRgb.Fallback, color);
        Assert.Equal(0x00, color.R);
        Assert.Equal(0x78, color.G);
        Assert.Equal(0xD4, color.B);
    }

    [Fact]
    public void Accent_reads_the_registry_abgr_dword_ahead_of_colorization()
    {
        var registry = unchecked((int)0xFF2B4AE3);
        var fromRegistry = WindowsAccent.FromRegistry(registry);
        Assert.Equal(0xE3, fromRegistry.R);
        Assert.Equal(0x4A, fromRegistry.G);
        Assert.Equal(0x2B, fromRegistry.B);
        var chosen = WindowsAccent.Resolve(registry, 0xFF0078D4);
        Assert.Equal(fromRegistry, chosen);
        Assert.Equal(new AccentRgb(0x00, 0x78, 0xD4), WindowsAccent.FromColorization(0xFF0078D4));
    }

    [Fact]
    public void Accent_uses_colorization_when_the_registry_value_is_missing_or_black()
    {
        var color = WindowsAccent.Resolve(null, 0xFF107C10);
        Assert.Equal(new AccentRgb(0x10, 0x7C, 0x10), color);
        Assert.Equal(new AccentRgb(0x10, 0x7C, 0x10), WindowsAccent.Resolve(unchecked((int)0xFF000000), 0xFF107C10));
        Assert.Equal(AccentRgb.Fallback, WindowsAccent.Resolve(0, 0));
    }

    [Fact]
    public void Outlined_pill_text_stays_grey_while_the_outline_uses_the_accent()
    {
        var accent = AccentRgb.Fallback;
        Assert.NotEqual(accent, AccentChrome.Text(dark: false));
        Assert.NotEqual(accent, AccentChrome.Text(dark: true));
        Assert.Equal(new AccentRgb(0xFF, 0xFF, 0xFF), AccentChrome.Fill(dark: false));
        Assert.NotEqual(AccentChrome.Fill(false), AccentChrome.Face(false, hover: true, pressed: false, accent));
        var hover = AccentChrome.Face(false, hover: true, pressed: false, accent);
        var pressed = AccentChrome.Face(false, hover: true, pressed: true, accent);
        Assert.True(pressed.B < hover.B || pressed.R < hover.R);
    }

    [Theory]
    [InlineData(BookmarkKind.Web, "Gmail", "https://mail.google.com")]
    [InlineData(BookmarkKind.File, "Holiday photo", @"C:\Pictures\holiday.jpg")]
    [InlineData(BookmarkKind.Folder, "Projects folder", @"C:\Projects")]
    [InlineData(BookmarkKind.Email, "Email Mum", "name@example.com")]
    public void Cue_text_follows_the_link_type(BookmarkKind kind, string title, string address)
    {
        Assert.Equal(title, BookmarkCues.Title(kind));
        Assert.Equal(address, BookmarkCues.Address(kind));
    }

    [Fact]
    public void Empty_title_takes_the_file_name_without_its_extension()
    {
        var decision = TitleFill.Decide("", null, @"C:\Pictures\holiday photo.jpg", BookmarkKind.File);
        Assert.True(decision.Replace);
        Assert.Equal("holiday photo", decision.Title);
        var folder = TitleFill.Decide("", null, @"C:\Work\Projects\", BookmarkKind.Folder);
        Assert.Equal("Projects", folder.Title);
        Assert.Equal(BookmarkKind.Folder, TitleFill.KindForPath(BookmarkKind.File, @"C:\Work\Projects\"));
    }

    [Fact]
    public void A_typed_title_is_kept_and_an_auto_title_can_be_replaced()
    {
        var typed = TitleFill.Decide("Email Mum", "Holiday photo", @"C:\Pictures\beach.jpg", BookmarkKind.File);
        Assert.False(typed.Replace);
        Assert.Equal("Email Mum", typed.Title);
        var auto = TitleFill.Decide("Holiday photo", "Holiday photo", @"C:\Pictures\beach.jpg", BookmarkKind.File);
        Assert.True(auto.Replace);
        Assert.Equal("beach", auto.Title);
        var cleared = TitleFill.Decide("beach", "beach", "", BookmarkKind.File);
        Assert.True(cleared.Replace);
        Assert.Equal("", cleared.Title);
        var web = TitleFill.Decide("", null, @"C:\Pictures\beach.jpg", BookmarkKind.Web);
        Assert.False(web.Replace);
    }

    [Theory]
    [InlineData("Give the bookmark a title.")]
    [InlineData("Enter a web address, like https://example.com.")]
    [InlineData("Only http and https links can be saved as web bookmarks.")]
    [InlineData("Choose a file or folder.")]
    [InlineData("Enter an email address.")]
    [InlineData("Choose what kind of shortcut this is.")]
    public void Validation_message_uses_the_full_row(string message)
    {
        var slots = BookmarkDialogLayout.Measure(1f, 520, DialogField.Website, message);
        var error = slots.Single(slot => slot.Name == "error");
        Assert.True(error.Bounds.Width >= 460);
        Assert.True(error.Bounds.Height >= 20);
        Assert.True(error.Bounds.Top < slots.Single(slot => slot.Name == "kindLabel").Bounds.Top);
        var narrow = BookmarkDialogLayout.ErrorHeight(1f, 160, "Only http and https links can be saved as web bookmarks.");
        var wide = BookmarkDialogLayout.ErrorHeight(1f, 480, "Give the bookmark a title.");
        Assert.True(narrow > wide);
    }

    [Theory]
    [InlineData(DialogField.Website)]
    [InlineData(DialogField.File)]
    [InlineData(DialogField.Email)]
    public void Link_type_sits_above_the_address_and_the_title(DialogField field)
    {
        var slots = BookmarkDialogLayout.Measure(1f, 520, field);
        Assert.False(BookmarkDialogLayout.HasOverlap(slots));
        var kind = slots.Single(slot => slot.Name == "segment");
        var address = slots.Single(slot => slot.Name == "address");
        var title = slots.Single(slot => slot.Name == "title");
        var copy = slots.Single(slot => slot.Name == "copy");
        Assert.True(slots.Single(slot => slot.Name == "kindLabel").Bounds.Bottom <= kind.Bounds.Top);
        Assert.True(kind.Bounds.Bottom <= slots.Single(slot => slot.Name == "addressLabel").Bounds.Top);
        Assert.True(address.Bounds.Bottom <= title.Bounds.Top);
        Assert.True(title.Bounds.Bottom <= copy.Bounds.Top);
        Assert.True(copy.Bounds.Bottom <= slots.Single(slot => slot.Name == "highlight").Bounds.Top);
    }

    [Fact]
    public void Settings_rows_leave_room_for_the_vertical_bar_so_the_horizontal_bar_stays_hidden()
    {
        var client = 640;
        var bar = 17;
        var margin = 16;
        var width = SettingsScroll.ContentWidth(client, margin, bar, verticalBarVisible: false);
        var childRight = margin + width;
        Assert.True(childRight <= client - bar);
        Assert.False(SettingsScroll.NeedsHorizontalBar(childRight, client - bar));
        var after = SettingsScroll.ContentWidth(client - bar, margin, bar, verticalBarVisible: true);
        Assert.Equal(client - bar - margin * 2, after);
        Assert.False(SettingsScroll.NeedsHorizontalBar(margin + after, client - bar));
    }
}
