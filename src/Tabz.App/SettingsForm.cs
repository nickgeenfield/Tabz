namespace Tabz.App;

internal sealed class SettingsForm : Form
{
    private readonly Library _library;
    private readonly Palette _theme;
    private bool _binding = true;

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
        ClientSize = new Size(760, 680);
        BackColor = theme.Page;
        Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point);
        AppIcons.Apply(this);
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = theme.Page };
        Controls.Add(scroll);
        var y = 16;
        var appearance = library.Document.Appearance;
        var settings = library.Document.Settings;

        y = Header(scroll, "Appearance", y);
        var themeBox = Choices(scroll, "Theme", y, "System", "Light", "Dark");
        themeBox.SelectedIndex = appearance.Theme switch { ThemeMode.Light => 1, ThemeMode.Dark => 2, _ => 0 };
        y += 64;
        var fontBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 24, Location = new Point(24, y + 20), Width = 320 };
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
        scroll.Controls.Add(Caption(theme, "Font", 24, y));
        scroll.Controls.Add(fontBox);
        y += 64;
        y = Header(scroll, "Bookmarks", y);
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
        scroll.Controls.Add(Caption(_theme, "Background choice", 24, y));
        var backgroundDetail = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Location = new Point(24, y + 20), Width = 320 };
        scroll.Controls.Add(backgroundDetail);
        y += 64;
        var fit = Choices(scroll, "Image fit", y, "Cover", "Fill", "Center", "Tile");
        fit.SelectedIndex = (int)appearance.ImageFit;
        y += 64;
        var imagePath = appearance.BackgroundImagePath;
        var browseImage = new QuietButton { Label = "Pick image", Theme = theme, Width = 120, Height = 34, Location = new Point(24, y) };
        var clearImage = new QuietButton { Label = "Clear image", Theme = theme, Width = 120, Height = 34, Location = new Point(156, y) };
        scroll.Controls.Add(browseImage);
        scroll.Controls.Add(clearImage);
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
        y = Header(scroll, "Bookmark groups", y);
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
        var icons = Choices(scroll, "Icons", y, "Favicons", "Glyphs");
        icons.SelectedIndex = appearance.Icons == IconMode.Glyphs ? 1 : 0;
        y += 64;
        var mono = Check(scroll, "Monochrome highlights", appearance.Monochrome, ref y);
        var copies = Check(scroll, "Show a copy button on every bookmark", appearance.ShowCopyButtons, ref y);
        var motion = Check(scroll, "Reduced motion", appearance.ReducedMotion, ref y);
        var animations = Check(scroll, "Animations", appearance.Animations, ref y);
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

        foreach (var box in new ComboBox[] { themeBox, fontBox, density, corners, backgroundDetail, fit, titles, surface, columns, count, width, gap, icons, layout })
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

        y = Header(scroll, "Dropbox backup", y);
        var backup = Check(scroll, "Mirror tabz-data.json into Dropbox on every save", settings.DropboxBackupEnabled, ref y);
        var folder = new TextField(theme, @"D:\Dropbox\Tabz") { Location = new Point(24, y), Width = 520 };
        folder.Box.Text = settings.DropboxBackupFolder ?? "";
        scroll.Controls.Add(folder);
        var browseBackup = new QuietButton { Label = "Browse", Theme = theme, Width = 96, Height = 34, Location = new Point(556, y) };
        scroll.Controls.Add(browseBackup);
        y += 46;
        var detect = new QuietButton { Label = "Use Dropbox folder", Theme = theme, Width = 170, Height = 34, Location = new Point(24, y) };
        scroll.Controls.Add(detect);
        y += 48;
        var backupNote = new Label
        {
            Text = "Dated snapshots are named like 2026.12.01 tabz-data.json and the latest 30 days are kept.",
            ForeColor = theme.Muted,
            Location = new Point(24, y),
            Size = new Size(680, 32)
        };
        scroll.Controls.Add(backupNote);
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

        y = Header(scroll, "Data file", y);
        var pathLabel = new Label { Text = library.DataFilePath, ForeColor = theme.Ink, Location = new Point(24, y), Size = new Size(700, 36) };
        scroll.Controls.Add(pathLabel);
        y += 40;
        var changeData = new QuietButton { Label = "Change", Theme = theme, Width = 100, Height = 34, Location = new Point(24, y) };
        var showData = new QuietButton { Label = "Show file", Theme = theme, Width = 110, Height = 34, Location = new Point(134, y) };
        scroll.Controls.Add(changeData);
        scroll.Controls.Add(showData);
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
        var templates = new QuietButton { Label = "Add from template", Theme = theme, Width = 170, Height = 34, Location = new Point(24, y) };
        templates.Click += (_, _) =>
        {
            var pick = TemplateForm.Pick(this, theme);
            if (pick == null) return;
            var op = _library.ApplyTemplate(pick.Value.Id, pick.Value.Links, _library.Document.ActiveSpaceId);
            if (!op.Ok) Prompts.Tell(this, theme, op.Error ?? "Nothing was added.");
        };
        scroll.Controls.Add(templates);
        y += 56;
        var status = new Label
        {
            Text = StatusText(),
            ForeColor = theme.Muted,
            Location = new Point(24, y),
            Size = new Size(700, 48)
        };
        scroll.Controls.Add(status);
        scroll.AutoScrollMinSize = new Size(0, y + 80);
        var close = new QuietButton { Label = "Close", Primary = true, Theme = theme, DialogResult = DialogResult.OK, Width = 100, Height = 34 };
        close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        close.Location = new Point(ClientSize.Width - 124, ClientSize.Height - 50);
        Controls.Add(close);
        close.BringToFront();
        CancelButton = close;
        AcceptButton = close;
        _binding = false;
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

    private int Header(Panel parent, string text, int y)
    {
        var label = new Label
        {
            Text = text,
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = _theme.Ink,
            Location = new Point(24, y)
        };
        parent.Controls.Add(label);
        return y + 28;
    }

    private static Label Caption(Palette theme, string text, int x, int y) =>
        new() { Text = text, AutoSize = true, ForeColor = theme.Muted, Location = new Point(x, y) };

    private ComboBox Choices(Panel parent, string caption, int y, params string[] items)
    {
        parent.Controls.Add(Caption(_theme, caption, 24, y));
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Location = new Point(24, y + 20), Width = 320 };
        box.Items.AddRange(items);
        parent.Controls.Add(box);
        return box;
    }

    private CheckBox Check(Panel parent, string text, bool value, ref int y)
    {
        var box = new CheckBox { Text = text, Checked = value, AutoSize = true, ForeColor = _theme.Ink, BackColor = _theme.Page, Location = new Point(24, y) };
        parent.Controls.Add(box);
        y += 28;
        return box;
    }

    private int Buttons(Panel parent, int y, Palette theme, params (string Label, Action Click)[] items)
    {
        var x = 24;
        foreach (var item in items)
        {
            var button = new QuietButton { Label = item.Label, Theme = theme, Width = 130, Height = 34, Location = new Point(x, y) };
            var click = item.Click;
            button.Click += (_, _) => click();
            parent.Controls.Add(button);
            x += 140;
        }
        return y + 48;
    }
}
