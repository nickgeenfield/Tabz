namespace Tabz.App;

internal sealed class SettingsForm : Form
{
    private readonly Library _library;
    private readonly Palette _theme;
    private bool _binding = true;
    private Panel _scroll = null!;
    private SettingsWheelFilter _wheel = null!;

    public SettingsForm(Library library, Palette theme)
    {
        _library = library;
        _theme = theme;
        Text = "Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(1040, 740);
        MinimumSize = new Size(960, 640);
        BackColor = SettingsPaint.Panel(theme.Dark);
        Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point);
        AppIcons.Apply(this);
        var scroll = new VerticalSettingsPanel { BackColor = SettingsPaint.Panel(theme.Dark) };
        _scroll = scroll;
        _wheel = new SettingsWheelFilter(this, scroll);
        var about = new AboutCard(theme);
        Controls.Add(scroll);
        Controls.Add(about);
        var y = 16;
        var appearance = library.Document.Appearance;
        var settings = library.Document.Settings;

        y = Header(scroll, "Appearance", y, "appearance");
        var themeBox = Choices(scroll, "Theme", y, "System", "Light", "Dark");
        themeBox.SelectedIndex = appearance.Theme switch { ThemeMode.Light => 1, ThemeMode.Dark => 2, _ => 0 };
        y += 64;
        var fontBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 24, Location = new Point(SettingsCards.Padding, y + 20), Width = 320, BackColor = SettingsPaint.Field(theme.Dark), ForeColor = theme.Ink, Tag = "field" };
        foreach (var font in FontChoices.All) fontBox.Items.Add(font);
        fontBox.DrawItem += (_, e) =>
        {
            if (e.Index < 0 || fontBox.Items[e.Index] is not FontChoice choice) return;
            using (var back = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? theme.Hover : theme.Page))
                e.Graphics.FillRectangle(back, e.Bounds);
            using var face = new Font(choice.PrimaryFamily, 10f, FontStyle.Regular, GraphicsUnit.Point);
            TextRenderer.DrawText(e.Graphics, choice.Label + "  ·  " + choice.Category, face, e.Bounds, theme.Ink, Ui.TextFlags);
        };
        fontBox.SelectedIndex = Math.Max(0, FontChoices.All.ToList().FindIndex(f => f.Id == appearance.FontId));
        Host.Controls.Add(Caption(theme, "Font", SettingsCards.Padding, y));
        Host.Controls.Add(fontBox);
        y += 64;
        y = Header(scroll, "Bookmarks", y, "bookmarks");
        var density = Choices(scroll, "Font size", y, "Compact", "Default", "Comfortable");
        density.SelectedIndex = (int)appearance.Density;
        y += 64;
        var corners = Choices(scroll, "Corners", y, "Rounded", "Square");
        corners.SelectedIndex = appearance.Corners == CornerStyle.Square ? 1 : 0;
        y += 64;
        var backgroundMode = Choices(scroll, "Background", y, "Pattern", "Pastel", "Gradient", "Image");
        backgroundMode.SelectedIndex = !string.IsNullOrEmpty(appearance.BackgroundImagePath) ? 3
            : !string.IsNullOrEmpty(appearance.GradientPreset) ? 2
            : !string.IsNullOrEmpty(appearance.BackgroundPreset) ? 1 : 0;
        y += 64;
        Host.Controls.Add(Caption(_theme, "Background choice", SettingsCards.Padding, y));
        var backgroundDetail = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Location = new Point(SettingsCards.Padding, y + 20), Width = 320, BackColor = SettingsPaint.Field(theme.Dark), ForeColor = theme.Ink, Tag = "field" };
        Host.Controls.Add(backgroundDetail);
        y += 64;
        var fit = Choices(scroll, "Image fit", y, "Cover", "Fill", "Center", "Tile");
        fit.SelectedIndex = (int)appearance.ImageFit;
        y += 64;
        var imagePath = appearance.BackgroundImagePath;
        var browseImage = new QuietButton { Label = "Pick image", Theme = theme, Width = 120, Height = 34, Location = new Point(SettingsCards.Padding, y) };
        var clearImage = new QuietButton { Label = "Clear image", Theme = theme, Width = 120, Height = 34, Location = new Point(156, y) };
        Host.Controls.Add(browseImage);
        Host.Controls.Add(clearImage);
        y += 48;
        var fillingDetail = false;
        void FillDetail()
        {
            fillingDetail = true;
            backgroundDetail.Items.Clear();
            switch (backgroundMode.SelectedIndex)
            {
                case 1:
                    foreach (var pastel in Backdrops.Pastels) backgroundDetail.Items.Add(pastel.Label);
                    backgroundDetail.SelectedIndex = Math.Max(0, Backdrops.Pastels.ToList().FindIndex(p => p.Id == (imagePath == null ? appearance.BackgroundPreset : appearance.BackgroundPreset)));
                    break;
                case 2:
                    foreach (var gradient in Backdrops.Gradients) backgroundDetail.Items.Add(gradient.Label);
                    backgroundDetail.SelectedIndex = Math.Max(0, Backdrops.Gradients.ToList().FindIndex(g => g.Id == appearance.GradientPreset));
                    break;
                case 3:
                    backgroundDetail.Items.Add("None");
                    backgroundDetail.Items.Add(string.IsNullOrEmpty(imagePath) ? "Choose an image" : Path.GetFileName(imagePath));
                    backgroundDetail.SelectedIndex = string.IsNullOrEmpty(imagePath) ? 0 : 1;
                    break;
                default:
                    backgroundDetail.Items.AddRange(new object[] { "Solid", "Subtle gradient", "Stripes", "Dots" });
                    backgroundDetail.SelectedIndex = appearance.Background switch
                    {
                        BackgroundStyle.SubtleGradient => 1,
                        BackgroundStyle.Stripes => 2,
                        BackgroundStyle.Dots => 3,
                        _ => 0
                    };
                    break;
            }
            fillingDetail = false;
        }
        FillDetail();
        y = Header(scroll, "Bookmark groups", y, "groups");
        var titles = Choices(scroll, "Group titles", y, "Clean", "Underlined");
        titles.SelectedIndex = appearance.TitleStyle == GroupTitleStyle.Underlined ? 1 : 0;
        y += 64;
        var surface = Choices(scroll, "Group surface", y, "Clear", "Separated");
        surface.SelectedIndex = appearance.Surface == GroupSurfaceStyle.Separated ? 1 : 0;
        y += 64;
        var columns = Choices(scroll, "Columns", y, "Fixed width", "Spread");
        columns.SelectedIndex = appearance.Columns == ColumnLayout.Spread ? 1 : 0;
        y += 64;
        var count = Choices(scroll, "Spread column count", y, "1", "2", "3", "4", "5", "6", "7", "8");
        count.SelectedIndex = Math.Clamp(appearance.ColumnCount, 1, 8) - 1;
        y += 64;
        var width = Choices(scroll, "Fixed column width", y, "180", "200", "228", "260", "300", "360");
        var widths = new[] { 180, 200, 228, 260, 300, 360 };
        width.SelectedIndex = Math.Max(0, Array.IndexOf(widths, widths.OrderBy(w => Math.Abs(w - appearance.FixedColumnWidth)).First()));
        y += 64;
        var gaps = new[] { 8, 12, 16, 20, 28, 40, 56 };
        var gap = Choices(scroll, "Column spacing", y, "8  Tight", "12", "16  Default", "20", "28", "40", "56  Wide");
        gap.SelectedIndex = Math.Max(0, Array.FindIndex(gaps, value => value == gaps.OrderBy(item => Math.Abs(item - appearance.ColumnGap)).First()));
        y += 64;
        var rowGaps = RowMetrics.Options;
        var rowGap = Choices(scroll, "Row spacing", y, "4  Default", "8", "12", "16", "20", "28", "40", "56  Wide");
        rowGap.SelectedIndex = Math.Max(0, Array.FindIndex(rowGaps, value => value == rowGaps.OrderBy(item => Math.Abs(item - appearance.RowGap)).First()));
        y += 64;
        var icons = Choices(scroll, "Icons", y, "Favicons", "Glyphs");
        icons.SelectedIndex = appearance.Icons == IconMode.Glyphs ? 1 : 0;
        y += 64;
        var mono = Check(scroll, "Monochrome highlights", appearance.Monochrome, ref y);
        var copies = Check(scroll, "Show a copy button on every bookmark", appearance.ShowCopyButtons, ref y);
        var motion = Check(scroll, "Reduced motion", appearance.ReducedMotion, ref y);
        var animations = Check(scroll, "Animations", appearance.Animations, ref y);
        y = Header(scroll, "Window", y, "window");
        var startup = Check(scroll, "Run at Windows startup", StartupService.IsEnabled(), ref y);
        var tray = Check(scroll, "Minimise to system tray", settings.MinimizeToTray, ref y);
        var layout = Choices(scroll, "Desktop layout", y, "Board", "Sidebar");
        layout.SelectedIndex = settings.Layout == DesktopLayout.Sidebar ? 1 : 0;
        y += 72;

        void PushAppearance()
        {
            if (_binding) return;
            var next = appearance.Copy();
            next.Theme = themeBox.SelectedIndex switch { 1 => ThemeMode.Light, 2 => ThemeMode.Dark, _ => ThemeMode.System };
            if (fontBox.SelectedItem is FontChoice choice) next.FontId = choice.Id;
            next.Density = (Density)Math.Max(0, density.SelectedIndex);
            next.Corners = corners.SelectedIndex == 1 ? CornerStyle.Square : CornerStyle.Rounded;
            next.ImageFit = (ImageFit)Math.Max(0, fit.SelectedIndex);
            next.ColumnGap = gaps[Math.Max(0, gap.SelectedIndex)];
            next.RowGap = rowGaps[Math.Max(0, rowGap.SelectedIndex)];
            next.BackgroundPreset = null;
            next.GradientPreset = null;
            next.BackgroundImagePath = null;
            switch (backgroundMode.SelectedIndex)
            {
                case 1:
                    next.Background = BackgroundStyle.Solid;
                    next.BackgroundPreset = Backdrops.Pastels[Math.Clamp(backgroundDetail.SelectedIndex, 0, Backdrops.Pastels.Count - 1)].Id;
                    break;
                case 2:
                    next.GradientPreset = Backdrops.Gradients[Math.Clamp(backgroundDetail.SelectedIndex, 0, Backdrops.Gradients.Count - 1)].Id;
                    break;
                case 3:
                    next.BackgroundImagePath = backgroundDetail.SelectedIndex <= 0 ? null : imagePath;
                    next.BackgroundPreset = null;
                    next.GradientPreset = null;
                    if (next.BackgroundImagePath == null) next.Background = BackgroundStyle.Solid;
                    break;
                default:
                    next.Background = backgroundDetail.SelectedIndex switch
                    {
                        1 => BackgroundStyle.SubtleGradient,
                        2 => BackgroundStyle.Stripes,
                        3 => BackgroundStyle.Dots,
                        _ => BackgroundStyle.Solid
                    };
                    break;
            }
            next.TitleStyle = titles.SelectedIndex == 1 ? GroupTitleStyle.Underlined : GroupTitleStyle.Clean;
            next.Surface = surface.SelectedIndex == 1 ? GroupSurfaceStyle.Separated : GroupSurfaceStyle.Clear;
            next.Columns = columns.SelectedIndex == 1 ? ColumnLayout.Spread : ColumnLayout.Fixed;
            next.ColumnCount = count.SelectedIndex + 1;
            next.FixedColumnWidth = widths[Math.Max(0, width.SelectedIndex)];
            next.Icons = icons.SelectedIndex == 1 ? IconMode.Glyphs : IconMode.Favicons;
            next.Monochrome = mono.Checked;
            next.ShowCopyButtons = copies.Checked;
            next.ReducedMotion = motion.Checked;
            next.Animations = animations.Checked;
            _library.SetAppearance(next);
            var plain = string.IsNullOrEmpty(next.BackgroundImagePath)
                && string.IsNullOrEmpty(next.BackgroundPreset)
                && string.IsNullOrEmpty(next.GradientPreset)
                && next.Background == BackgroundStyle.Solid;
            _library.ApplySpaceBackground(_library.Document.ActiveSpaceId, next, plain);
            var current = _library.Document.Settings.Copy();
            current.Layout = layout.SelectedIndex == 1 ? DesktopLayout.Sidebar : DesktopLayout.Main;
            current.MinimizeToTray = tray.Checked;
            _library.SetSettings(current);
            StartupService.Set(startup.Checked);
        }

        foreach (var box in new ComboBox[] { themeBox, fontBox, density, corners, backgroundDetail, fit, titles, surface, columns, count, width, gap, rowGap, icons, layout })
            box.SelectedIndexChanged += (_, _) => { if (!fillingDetail) PushAppearance(); };
        backgroundMode.SelectedIndexChanged += (_, _) =>
        {
            if (_binding) return;
            FillDetail();
            PushAppearance();
        };
        browseImage.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Title = "Background image", Filter = "Images|*.png;*.jpg;*.jpeg;*.webp;*.bmp" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            imagePath = dialog.FileName;
            backgroundMode.SelectedIndex = 3;
            FillDetail();
            PushAppearance();
        };
        clearImage.Click += (_, _) =>
        {
            imagePath = null;
            if (backgroundMode.SelectedIndex == 3) backgroundMode.SelectedIndex = 0;
            FillDetail();
            PushAppearance();
        };
        mono.CheckedChanged += (_, _) => PushAppearance();
        copies.CheckedChanged += (_, _) => PushAppearance();
        motion.CheckedChanged += (_, _) => PushAppearance();
        animations.CheckedChanged += (_, _) => PushAppearance();
        startup.CheckedChanged += (_, _) => PushAppearance();
        tray.CheckedChanged += (_, _) => PushAppearance();

        y = Header(scroll, "Dropbox backup", y, "backup");
        var backup = Check(scroll, "Mirror tabz-data.json into Dropbox on every save", settings.DropboxBackupEnabled, ref y);
        var folder = new TextField(theme, @"D:\Dropbox\Tabz") { Location = new Point(SettingsCards.Padding, y), Width = 520, Tag = "field" };
        folder.Box.Text = settings.DropboxBackupFolder ?? "";
        Host.Controls.Add(folder);
        var browseBackup = new QuietButton { Label = "Browse", Theme = theme, Width = 96, Height = 34, Location = new Point(556, y) };
        Host.Controls.Add(browseBackup);
        y += 46;
        var detect = new QuietButton { Label = "Use Dropbox folder", Theme = theme, Width = 170, Height = 34, Location = new Point(SettingsCards.Padding, y) };
        Host.Controls.Add(detect);
        y += 48;
        var backupNote = new Label
        {
            Text = "Dated snapshots are named like 2026.12.01 tabz-data.json and the latest 30 days are kept.",
            ForeColor = theme.Muted,
            Location = new Point(SettingsCards.Padding, y),
            Size = new Size(320, 32),
            Tag = "field"
        };
        Host.Controls.Add(backupNote);
        y += 40;

        void PushBackup()
        {
            if (_binding) return;
            var current = _library.Document.Settings.Copy();
            current.DropboxBackupEnabled = backup.Checked;
            current.DropboxBackupFolder = folder.Box.Text.Trim();
            _library.SetSettings(current);
        }
        backup.CheckedChanged += (_, _) =>
        {
            if (backup.Checked && string.IsNullOrWhiteSpace(folder.Box.Text))
            {
                var found = DropboxBackup.DetectBackupFolder();
                if (!string.IsNullOrEmpty(found)) folder.Box.Text = found;
                else Prompts.Tell(this, theme, "No Dropbox folder was found at D:\\Dropbox or in your user profile. Choose a folder.");
            }
            PushBackup();
        };
        folder.Box.Leave += (_, _) => PushBackup();
        browseBackup.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog { Description = "Dropbox backup folder", UseDescriptionForTitle = true };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                folder.Box.Text = dialog.SelectedPath;
                backup.Checked = true;
                PushBackup();
            }
        };
        detect.Click += (_, _) =>
        {
            var found = DropboxBackup.DetectBackupFolder();
            if (string.IsNullOrEmpty(found))
            {
                Prompts.Tell(this, theme, "No Dropbox folder was found at D:\\Dropbox or in your user profile.");
                return;
            }
            folder.Box.Text = found;
            backup.Checked = true;
            PushBackup();
        };

        y = Header(scroll, "Data file", y, "data");
        var pathLabel = new Label { Text = library.DataFilePath, ForeColor = theme.Ink, BackColor = SettingsPaint.Card(theme.Dark), Location = new Point(SettingsCards.Padding, y), Size = new Size(700, 36), Tag = "field" };
        Host.Controls.Add(pathLabel);
        y += 40;
        var changeData = new QuietButton { Label = "Change", Theme = theme, Width = 100, Height = 34, Location = new Point(SettingsCards.Padding, y) };
        var showData = new QuietButton { Label = "Show file", Theme = theme, Width = 110, Height = 34, Location = new Point(134, y) };
        Host.Controls.Add(changeData);
        Host.Controls.Add(showData);
        y += 48;
        changeData.Click += (_, _) =>
        {
            using var dialog = new SaveFileDialog { Title = "Choose the data file", Filter = "JSON|*.json", FileName = "tabz-data.json", OverwritePrompt = false };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            var op = _library.SetDataFilePath(dialog.FileName);
            pathLabel.Text = _library.DataFilePath;
            if (!op.Ok) Prompts.Tell(this, theme, op.Error ?? "Couldn't move the data file.");
        };
        showData.Click += (_, _) =>
        {
            try { WindowsShell.Reveal(_library.DataFilePath); }
            catch (Exception ex) { Prompts.Tell(this, theme, ex.Message); }
        };

        y = Header(scroll, "Import and export", y);
        y = Buttons(scroll, y, theme,
            ("Import HTML", () => ImportHtml()),
            ("Export HTML", () => ExportHtml()),
            ("Merge JSON", () => MergeJson()),
            ("Export JSON", () => ExportJson()));
        var templates = new QuietButton { Label = "Add from template", Theme = theme, Width = 170, Height = 34, Location = new Point(SettingsCards.Padding, y) };
        templates.Click += (_, _) =>
        {
            var pick = TemplateForm.Pick(this, theme);
            if (pick == null) return;
            var op = _library.ApplyTemplate(pick.Value.Id, pick.Value.Links, _library.Document.ActiveSpaceId);
            if (!op.Ok) Prompts.Tell(this, theme, op.Error ?? "Nothing was added.");
        };
        Host.Controls.Add(templates);
        y += 56;
        var status = new Label
        {
            Text = StatusText(),
            ForeColor = theme.Muted,
            Location = new Point(SettingsCards.Padding, y),
            Size = new Size(320, 48),
            Tag = "field"
        };
        Host.Controls.Add(status);
        if (_card != null) _card.Close(y);
        var close = new QuietButton { Label = "Close", Primary = true, Outlined = true, ShowTick = false, Theme = theme, DialogResult = DialogResult.OK, Width = 112, Height = 36 };
        Controls.Add(close);
        void PlaceChrome()
        {
            var plan = AboutPlacement.Measure(Math.Max(1f, DeviceDpi / 96f), ClientSize.Width, ClientSize.Height);
            scroll.SetBounds(plan.Scroll.X, plan.Scroll.Y, plan.Scroll.Width, plan.Scroll.Height);
            StackCards();
            about.SetBounds(plan.Card.X, plan.Card.Y, plan.Card.Width, plan.Card.Height);
            close.SetBounds(plan.Close.X, plan.Close.Y, plan.Close.Width, plan.Close.Height);
            about.BringToFront();
            close.BringToFront();
        }
        Resize += (_, _) => PlaceChrome();
        PlaceChrome();
        void RestoreAppearance()
        {
            var next = _library.Document.Appearance.Copy();
            SectionDefaults.Appearance(next);
            _library.SetAppearance(next);
            Sync();
        }
        void RestoreBookmarks()
        {
            var next = _library.Document.Appearance.Copy();
            SectionDefaults.Bookmarks(next);
            _library.SetAppearance(next);
            _library.ApplySpaceBackground(_library.Document.ActiveSpaceId, next, plain: true);
            Sync();
        }
        void RestoreGroups()
        {
            var next = _library.Document.Appearance.Copy();
            SectionDefaults.Groups(next);
            _library.SetAppearance(next);
            Sync();
        }
        void RestoreWindow()
        {
            var next = _library.Document.Settings.Copy();
            SectionDefaults.Window(next);
            _library.SetSettings(next);
            StartupService.Set(false);
            Sync();
        }
        void RestoreBackup()
        {
            var next = _library.Document.Settings.Copy();
            SectionDefaults.Backup(next);
            _library.SetSettings(next);
            Sync();
        }
        void RestoreDataFile()
        {
            var op = _library.SetDataFilePath(DataLocator.DefaultFile(_library.AppDirectory));
            if (!op.Ok) Prompts.Tell(this, theme, op.Error ?? "Couldn't use the default data file.");
            Sync();
        }
        void Sync()
        {
            _binding = true;
            var look = _library.Document.Appearance;
            var current = _library.Document.Settings;
            themeBox.SelectedIndex = look.Theme switch { ThemeMode.Light => 1, ThemeMode.Dark => 2, _ => 0 };
            fontBox.SelectedIndex = Math.Max(0, FontChoices.All.ToList().FindIndex(f => f.Id == look.FontId));
            density.SelectedIndex = (int)look.Density;
            corners.SelectedIndex = look.Corners == CornerStyle.Square ? 1 : 0;
            imagePath = look.BackgroundImagePath;
            backgroundMode.SelectedIndex = !string.IsNullOrEmpty(look.BackgroundImagePath) ? 3
                : !string.IsNullOrEmpty(look.GradientPreset) ? 2
                : !string.IsNullOrEmpty(look.BackgroundPreset) ? 1 : 0;
            FillDetail();
            fit.SelectedIndex = (int)look.ImageFit;
            titles.SelectedIndex = look.TitleStyle == GroupTitleStyle.Underlined ? 1 : 0;
            surface.SelectedIndex = look.Surface == GroupSurfaceStyle.Separated ? 1 : 0;
            columns.SelectedIndex = look.Columns == ColumnLayout.Spread ? 1 : 0;
            count.SelectedIndex = Math.Clamp(look.ColumnCount, 1, 8) - 1;
            width.SelectedIndex = Math.Max(0, Array.IndexOf(widths, widths.OrderBy(w => Math.Abs(w - look.FixedColumnWidth)).First()));
            gap.SelectedIndex = Math.Max(0, Array.FindIndex(gaps, value => value == gaps.OrderBy(item => Math.Abs(item - look.ColumnGap)).First()));
            rowGap.SelectedIndex = Math.Max(0, Array.FindIndex(rowGaps, value => value == rowGaps.OrderBy(item => Math.Abs(item - look.RowGap)).First()));
            icons.SelectedIndex = look.Icons == IconMode.Glyphs ? 1 : 0;
            mono.Checked = look.Monochrome;
            copies.Checked = look.ShowCopyButtons;
            motion.Checked = look.ReducedMotion;
            animations.Checked = look.Animations;
            startup.Checked = StartupService.IsEnabled();
            tray.Checked = current.MinimizeToTray;
            layout.SelectedIndex = current.Layout == DesktopLayout.Sidebar ? 1 : 0;
            backup.Checked = current.DropboxBackupEnabled;
            folder.Box.Text = current.DropboxBackupFolder ?? "";
            pathLabel.Text = _library.DataFilePath;
            _binding = false;
        }
        _restores["appearance"] = RestoreAppearance;
        _restores["bookmarks"] = RestoreBookmarks;
        _restores["groups"] = RestoreGroups;
        _restores["window"] = RestoreWindow;
        _restores["backup"] = RestoreBackup;
        _restores["data"] = RestoreDataFile;
        CancelButton = close;
        AcceptButton = close;
        _binding = false;
        Shown += (_, _) => Application.AddMessageFilter(_wheel);
        FormClosed += (_, _) => Application.RemoveMessageFilter(_wheel);
    }

    private string StatusText()
    {
        var save = _library.LastSaveError == null ? "Saves are writing beside the app." : "Last save failed: " + _library.LastSaveError;
        var backup = _library.LastBackupError == null ? "" : " Backup: " + _library.LastBackupError;
        return save + backup;
    }

    private void ImportHtml() => DataActions.ImportHtml(this, _library, _theme);

    private void ExportHtml() => DataActions.ExportHtml(this, _library);

    private void MergeJson() => DataActions.MergeJson(this, _library, _theme);

    private void ExportJson() => DataActions.ExportJson(this, _library);

    private readonly Dictionary<string, Action> _restores = new();
    private readonly List<SectionCard> _cards = new();
    private SectionCard? _card;
    private Panel Host => _card!;

    private int Header(Panel scroll, string text, int y, string? restoreKey = null)
    {
        if (_card != null) _card.Close(y);
        _card = new SectionCard(_theme, text, restoreKey, _restores);
        _cards.Add(_card);
        scroll.Controls.Add(_card);
        return 56;
    }

    private void StackCards()
    {
        if (_cards.Count == 0) return;
        var scale = Math.Max(1f, DeviceDpi / 96f);
        var margin = SettingsCards.Scale(scale, SettingsCards.Margin);
        var gap = SettingsCards.Scale(scale, SettingsCards.Gap);
        var scroll = _cards[0].Parent;
        var client = scroll?.ClientSize.Width ?? 640;
        var barVisible = scroll is ScrollableControl scrollable && scrollable.VerticalScroll.Visible;
        var width = Math.Max(SettingsCards.Scale(scale, 160), SettingsScroll.ContentWidth(client, margin, SystemInformation.VerticalScrollBarWidth, barVisible));
        var top = margin;
        foreach (var card in _cards)
        {
            card.SetBounds(margin, top, width, card.PreferredHeight);
            card.Reflow();
            top += card.Height + gap;
        }
        if (scroll is ScrollableControl panel)
        {
            panel.AutoScrollMinSize = new Size(0, top + margin);
            panel.HorizontalScroll.Enabled = false;
            if (panel is VerticalSettingsPanel vertical)
                vertical.LockHorizontal();
        }
    }

    private static Label Caption(Palette theme, string text, int x, int y) =>
        new() { Text = text, AutoSize = true, ForeColor = theme.Muted, BackColor = SettingsPaint.Card(theme.Dark), Location = new Point(x, y) };

    private ComboBox Choices(Panel parent, string caption, int y, params string[] items)
    {
        Host.Controls.Add(Caption(_theme, caption, SettingsCards.Padding, y));
        var box = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            Location = new Point(SettingsCards.Padding, y + 20),
            Width = 320,
            BackColor = SettingsPaint.Field(_theme.Dark),
            ForeColor = _theme.Ink,
            Tag = "field"
        };
        box.Items.AddRange(items);
        Host.Controls.Add(box);
        return box;
    }

    private CheckBox Check(Panel parent, string text, bool value, ref int y)
    {
        var box = new CheckBox { Text = text, Checked = value, AutoSize = true, ForeColor = _theme.Ink, BackColor = SettingsPaint.Card(_theme.Dark), Location = new Point(SettingsCards.Padding, y) };
        Host.Controls.Add(box);
        y += 28;
        return box;
    }

    private sealed class AboutCard : Control
    {
        private readonly Palette _theme;

        public AboutCard(Palette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = theme.Page;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(SettingsPaint.Panel(_theme.Dark));
            var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using var path = Geo.Round(rect, SettingsCards.Radius);
            using var fill = new SolidBrush(SettingsPaint.Card(_theme.Dark));
            using var pen = new Pen(SettingsPaint.Border(_theme.Dark));
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
            if (AppIcons.Logo != null)
                g.DrawImage(AppIcons.Logo, new Rectangle(18, 18, 40, 40));
            TextRenderer.DrawText(g, AboutCopy.Name, _theme.Strong, new Rectangle(68, 16, Width - 84, 28), _theme.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, AboutCopy.Summary, _theme.Small, new Rectangle(18, 70, Width - 36, 44), _theme.Muted, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, AboutCopy.Copyright, _theme.Small, new Rectangle(18, Height - 62, Width - 36, 20), _theme.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, AboutCopy.VersionLine, _theme.Small, new Rectangle(18, Height - 38, Width - 36, 20), _theme.Faint, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    private int Buttons(Panel parent, int y, Palette theme, params (string Label, Action Click)[] items)
    {
        var x = SettingsCards.Padding;
        foreach (var item in items)
        {
            var button = new QuietButton { Label = item.Label, Theme = theme, Width = 130, Height = 34, Location = new Point(x, y) };
            var click = item.Click;
            button.Click += (_, _) => click();
            Host.Controls.Add(button);
            x += 140;
        }
        return y + 48;
    }
}

internal sealed class VerticalSettingsPanel : Panel
{
    private bool _clamping;

    public VerticalSettingsPanel()
    {
        AutoScroll = true;
        HorizontalScroll.Enabled = false;
    }

    public void LockHorizontal()
    {
        if (_clamping) return;
        _clamping = true;
        try
        {
            var limit = Math.Max(0, ClientSize.Width);
            foreach (Control child in Controls)
            {
                if (child.Right > limit && child.Left >= 0 && child.Left < limit)
                    child.Width = Math.Max(40, limit - child.Left);
            }
            HorizontalScroll.Enabled = false;
            Native.HideHorizontalBar(this);
        }
        finally
        {
            _clamping = false;
        }
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        LockHorizontal();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        LockHorizontal();
    }
}

internal static class SettingsPaint
{
    public static Color Panel(bool dark) => ColorTranslator.FromHtml(dark ? SettingsCards.DarkPanel : SettingsCards.LightPanel);
    public static Color Card(bool dark) => ColorTranslator.FromHtml(dark ? SettingsCards.DarkCard : SettingsCards.LightCard);
    public static Color Border(bool dark) => ColorTranslator.FromHtml(dark ? SettingsCards.DarkBorder : SettingsCards.LightBorder);
    public static Color Field(bool dark) => ColorTranslator.FromHtml(dark ? SettingsCards.DarkField : SettingsCards.FieldFill);
}

internal sealed class SectionCard : Panel
{
    private readonly Palette _theme;
    private readonly string? _resetKey;
    private readonly Dictionary<string, Action> _restores;
    private readonly ResetGlyph _reset;
    public int PreferredHeight { get; private set; } = 80;

    public SectionCard(Palette theme, string title, string? resetKey, Dictionary<string, Action> restores)
    {
        _theme = theme;
        _resetKey = resetKey;
        _restores = restores;
        Title = title;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = SettingsPaint.Card(theme.Dark);
        _reset = new ResetGlyph(theme) { Visible = resetKey != null };
        _reset.Click += (_, _) =>
        {
            if (_resetKey != null && _restores.TryGetValue(_resetKey, out var restore)) restore();
        };
        Controls.Add(_reset);
        var tip = new ToolTip { InitialDelay = 300 };
        tip.SetToolTip(_reset, "Restore defaults");
    }

    public string Title { get; }

    public void Close(int contentBottom) => PreferredHeight = Math.Max(72, contentBottom + SettingsCards.Padding);

    public void Reflow()
    {
        var field = SettingsCards.Field(1f, Width, 0, 28);
        foreach (Control child in Controls)
        {
            if (ReferenceEquals(child, _reset)) continue;
            if (child is ComboBox or TextField || (child.Tag as string) == "field")
            {
                child.Left = field.X;
                child.Width = field.Width;
            }
        }
        foreach (Control child in Controls)
        {
            if (child is not QuietButton button) continue;
            foreach (Control other in Controls)
            {
                if (other is not TextField fieldBox || Math.Abs(fieldBox.Top - button.Top) > 6) continue;
                fieldBox.Width = Math.Max(80, Width - SettingsCards.Padding * 2 - button.Width - 8);
                button.Left = fieldBox.Right + 8;
            }
        }
        var buttonRows = Controls.OfType<QuietButton>().GroupBy(button => button.Top);
        foreach (var row in buttonRows)
        {
            var list = row.OrderBy(button => button.Left).ToList();
            if (list.Count < 2) continue;
            var gap = 8;
            var available = Math.Max(80, Width - SettingsCards.Padding * 2);
            var each = Math.Max(72, Math.Min(130, (available - gap * (list.Count - 1)) / list.Count));
            var x = SettingsCards.Padding;
            foreach (var button in list)
            {
                button.SetBounds(x, button.Top, each, button.Height);
                x += each + gap;
            }
        }
        var limit = Math.Max(SettingsCards.Padding + 40, Width - SettingsCards.Padding);
        foreach (Control child in Controls)
        {
            if (ReferenceEquals(child, _reset)) continue;
            if (child.Left < SettingsCards.Padding)
                child.Left = SettingsCards.Padding;
            if (child.Right > limit)
                child.Width = Math.Max(40, limit - child.Left);
        }
        var reset = SettingsCards.ResetIcon(Math.Max(1f, DeviceDpi / 96f), Width);
        _reset.SetBounds(reset.X, reset.Y, reset.Width, reset.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Parent?.BackColor ?? SettingsPaint.Panel(_theme.Dark));
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Geo.Round(rect, SettingsCards.Radius);
        using var fill = new SolidBrush(SettingsPaint.Card(_theme.Dark));
        using var pen = new Pen(SettingsPaint.Border(_theme.Dark));
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
        var heading = SettingsCards.Heading(Math.Max(1f, DeviceDpi / 96f), Width);
        TextRenderer.DrawText(g, Title, new Font(Font, FontStyle.Bold), new Rectangle(heading.X, heading.Y, heading.Width, heading.Height), _theme.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        using var line = new Pen(SettingsPaint.Border(_theme.Dark));
        var y = heading.Bottom + 6;
        g.DrawLine(line, SettingsCards.Padding, y, Width - SettingsCards.Padding, y);
    }
}

internal sealed class ResetGlyph : Control
{
    private readonly Palette _theme;
    private bool _hover;

    public ResetGlyph(Palette theme)
    {
        _theme = theme;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
        Size = new Size(SettingsCards.Reset, SettingsCards.Reset);
        AccessibleName = "Restore defaults";
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        var mark = ResetArrow.Measure(Math.Min(Width, Height));
        if (_hover)
        {
            using var wash = new SolidBrush(Color.FromArgb(_theme.Dark ? 48 : 32, _theme.Ink));
            g.FillEllipse(wash, 0, 0, Width - 1, Height - 1);
        }
        var ink = _theme.Dark ? Color.FromArgb(230, 237, 243) : Color.FromArgb(55, 60, 68);
        using var pen = new Pen(ink, Math.Max(1.25f, mark.Radius * 0.28f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        var box = new RectangleF(mark.CenterX - mark.Radius, mark.CenterY - mark.Radius, mark.Radius * 2f, mark.Radius * 2f);
        g.DrawArc(pen, box, mark.StartAngle, mark.Sweep);
        using var head = new SolidBrush(ink);
        g.FillPolygon(head, new[]
        {
            new PointF(mark.TipX, mark.TipY),
            new PointF(mark.WingAX, mark.WingAY),
            new PointF(mark.WingBX, mark.WingBY)
        });
    }
}

internal sealed class SettingsWheelFilter : IMessageFilter
{
    private readonly Form _form;
    private readonly ScrollableControl _scroll;

    public SettingsWheelFilter(Form form, ScrollableControl scroll)
    {
        _form = form;
        _scroll = scroll;
    }

    public bool PreFilterMessage(ref Message message)
    {
        if (message.Msg != SettingsWheel.Message || _form.IsDisposed || !_form.Visible) return false;
        var choice = SettingsWheel.Decide(Form.ActiveForm == _form);
        if (!choice.ScrollPanel || choice.ChangeControl) return false;
        var delta = SettingsWheel.Delta(message.WParam.ToInt64());
        var current = -_scroll.AutoScrollPosition.Y;
        var max = Math.Max(0, _scroll.DisplayRectangle.Height - _scroll.ClientSize.Height);
        var next = SettingsWheel.NextOffset(current, delta, max);
        _scroll.AutoScrollPosition = new Point(0, next);
        return true;
    }
}
