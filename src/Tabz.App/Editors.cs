namespace Tabz.App;

internal sealed class CueTextBox : TextBox
{
    public string CueText { get; set; } = "";
    public Color CueColor { get; set; } = Color.FromArgb(168, 174, 182);

    public void SetCue(string text)
    {
        CueText = text ?? "";
        Invalidate();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x000F && TextLength == 0 && CueText.Length > 0)
            PaintCue();
    }

    private void PaintCue()
    {
        using var g = CreateGraphics();
        var flags = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        flags |= Multiline ? TextFormatFlags.Top | TextFormatFlags.WordBreak : TextFormatFlags.VerticalCenter;
        var rect = ClientRectangle;
        if (rect.Width > 4) rect.Width -= 2;
        TextRenderer.DrawText(g, CueText, Font, rect, CueColor, BackColor, flags);
    }
}

internal sealed class TextField : Panel
{
    public CueTextBox Box { get; }

    public TextField(Palette theme, string cue, bool multiline = false)
    {
        Height = multiline ? 72 : 40;
        AutoScroll = false;
        BackColor = theme.Input;
        Box = new CueTextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = theme.Input,
            ForeColor = theme.Ink,
            CueText = cue,
            CueColor = theme.Faint,
            Multiline = multiline,
            ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None
        };
        Controls.Add(Box);
        Resize += (_, _) =>
        {
            Box.SetBounds(8, 8, Math.Max(8, Width - 16), Math.Max(16, Height - 14));
        };
    }

    public void SetCue(string cue) => Box.SetCue(cue);

    protected override void OnPaint(PaintEventArgs e)
    {
        using var pen = new Pen(Color.FromArgb(210, 210, 214));
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}

internal static class Prompts
{
    public static string? Ask(IWin32Window owner, Palette theme, string title, string label, string value = "")
    {
        using var form = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            ClientSize = new Size(420, 168),
            BackColor = theme.Page,
            Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point),
            Icon = AppIcons.Icon
        };
        var caption = new Label { Text = label, AutoSize = true, ForeColor = theme.Muted, Location = new Point(20, 18) };
        var field = new TextField(theme, "") { Location = new Point(20, 42), Width = 380 };
        field.Box.Text = value;
        var cancel = new QuietButton { Label = "Cancel", Theme = theme, DialogResult = DialogResult.Cancel, Width = 96, Height = 34, Location = new Point(196, 112) };
        var ok = new QuietButton { Label = "Save", Primary = true, Theme = theme, DialogResult = DialogResult.OK, Width = 96, Height = 34, Location = new Point(302, 112) };
        form.Controls.AddRange(new Control[] { caption, field, cancel, ok });
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        form.Shown += (_, _) => FocusSafe.SelectAll(field.Box);
        return form.ShowDialog(owner) == DialogResult.OK ? field.Box.Text.Trim() : null;
    }

    public static (string Name, string Color)? AskSubgroup(IWin32Window owner, Palette theme)
    {
        using var form = new Form
        {
            Text = "New subgroup",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            ClientSize = new Size(420, 210),
            BackColor = theme.Page,
            Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point),
            Icon = AppIcons.Icon
        };
        var caption = new Label { Text = "Name", AutoSize = true, ForeColor = theme.Muted, Location = new Point(20, 16) };
        var field = new TextField(theme, "Google") { Location = new Point(20, 38), Width = 380 };
        var colorLabel = new Label { Text = "Dot", AutoSize = true, ForeColor = theme.Muted, Location = new Point(20, 86) };
        var selected = "blue";
        var swatches = new List<Swatch>();
        var x = 20;
        foreach (var color in PaletteColors.Dots)
        {
            var swatch = new Swatch(theme, color) { Location = new Point(x, 112), Selected = color == selected };
            var choice = color;
            swatch.Click += (_, _) =>
            {
                selected = choice;
                foreach (var item in swatches) item.Selected = item.Color == selected;
            };
            swatches.Add(swatch);
            form.Controls.Add(swatch);
            x += 32;
        }
        var cancel = new QuietButton { Label = "Cancel", Theme = theme, DialogResult = DialogResult.Cancel, Width = 96, Height = 34, Location = new Point(196, 160) };
        var ok = new QuietButton { Label = "Add", Primary = true, Theme = theme, DialogResult = DialogResult.OK, Width = 96, Height = 34, Location = new Point(302, 160) };
        form.Controls.AddRange(new Control[] { caption, field, colorLabel, cancel, ok });
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        if (form.ShowDialog(owner) != DialogResult.OK) return null;
        var name = field.Box.Text.Trim();
        if (name.Length == 0) return null;
        return (name, selected);
    }

    public static (bool NewSpace, string Name)? AskImport(IWin32Window owner, Palette theme, string currentSpace, string suggestedName)
    {
        using var form = new Form
        {
            Text = "Import bookmarks",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            ClientSize = new Size(440, 236),
            BackColor = theme.Page,
            Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point),
            Icon = AppIcons.Icon
        };
        var caption = new Label
        {
            Text = "Where should these bookmarks go?",
            AutoSize = false,
            ForeColor = theme.Ink,
            Location = new Point(20, 16),
            Size = new Size(400, 22)
        };
        var current = new RadioButton
        {
            Text = "Current space (" + currentSpace + ")",
            Checked = true,
            AutoSize = true,
            ForeColor = theme.Ink,
            Location = new Point(20, 52),
            BackColor = theme.Page
        };
        var fresh = new RadioButton
        {
            Text = "New space",
            AutoSize = true,
            ForeColor = theme.Ink,
            Location = new Point(20, 84),
            BackColor = theme.Page
        };
        var field = new TextField(theme, "Space name") { Location = new Point(20, 116), Width = 400 };
        field.Box.Text = suggestedName;
        field.Enabled = false;
        fresh.CheckedChanged += (_, _) => field.Enabled = fresh.Checked;
        var cancel = new QuietButton { Label = "Cancel", Theme = theme, DialogResult = DialogResult.Cancel, Width = 96, Height = 34, Location = new Point(216, 180) };
        var ok = new QuietButton { Label = "Import", Primary = true, Theme = theme, DialogResult = DialogResult.OK, Width = 96, Height = 34, Location = new Point(322, 180) };
        form.Controls.AddRange(new Control[] { caption, current, fresh, field, cancel, ok });
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        if (form.ShowDialog(owner) != DialogResult.OK) return null;
        if (!fresh.Checked) return (false, currentSpace);
        var name = field.Box.Text.Trim();
        if (name.Length == 0) name = suggestedName;
        return (true, name);
    }

    public static void Tell(IWin32Window owner, Palette theme, string message)
    {
        using var form = new Form
        {
            Text = "Tabz",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            ClientSize = new Size(420, 150),
            BackColor = theme.Page,
            Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point),
            Icon = AppIcons.Icon
        };
        var body = new Label { Text = message, ForeColor = theme.Ink, Location = new Point(20, 18), Size = new Size(380, 64) };
        var ok = new QuietButton { Label = "OK", Primary = true, Theme = theme, DialogResult = DialogResult.OK, Width = 96, Height = 34, Location = new Point(302, 98) };
        form.Controls.Add(body);
        form.Controls.Add(ok);
        form.AcceptButton = ok;
        form.CancelButton = ok;
        form.ShowDialog(owner);
    }
}

internal sealed class Swatch : Control
{
    private readonly Palette _theme;
    public string ColorName { get; }
    private bool _selected;
    public bool Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            Invalidate();
        }
    }
    public string Color => ColorName;

    public Swatch(Palette theme, string color)
    {
        _theme = theme;
        ColorName = color;
        Size = new Size(22, 22);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? _theme.Page);
        var dot = ColorName == "none" ? _theme.Faint : _theme.Dot(ColorName);
        if (ColorName == "none")
        {
            using var pen = new Pen(_theme.Faint, 1.4f);
            g.DrawEllipse(pen, 2, 2, 16, 16);
            g.DrawLine(pen, 6, 16, 16, 6);
        }
        else
        {
            using var brush = new SolidBrush(dot);
            g.FillEllipse(brush, 3, 3, 15, 15);
        }
        if (!Selected) return;
        using var gap = new Pen(Parent?.BackColor ?? _theme.Page, 2.2f);
        g.DrawEllipse(gap, 0.5f, 0.5f, 20, 20);
        using var ring = new Pen(System.Drawing.Color.Black, 2f);
        g.DrawEllipse(ring, 0, 0, 21, 21);
    }
}

internal sealed class BookmarkRequest
{
    public required Bookmark Bookmark { get; init; }
    public required string SpaceId { get; init; }
    public string? GroupId { get; init; }
    public string? SubgroupId { get; init; }
    public string? NewGroupName { get; init; }
    public bool Delete { get; init; }
}

internal sealed class BookmarkEditor : Form
{
    private readonly Palette _theme;
    private readonly TabzDocument _document;
    private readonly bool _editing;
    private readonly TextField _title;
    private readonly ComboBox _kind;
    private readonly TextField _url;
    private readonly TextField _path;
    private readonly QuietButton _browse;
    private readonly TextField _email;
    private readonly TextField _subject;
    private readonly TextField _body;
    private readonly CheckBox _copy;
    private readonly ComboBox _space;
    private readonly ComboBox _group;
    private readonly ComboBox _subgroup;
    private readonly TextField _newGroup;
    private readonly Label _error;
    private readonly List<Swatch> _swatches = new();
    private readonly QuietButton _cancel;
    private readonly QuietButton _save;
    private readonly QuietButton _newGroupButton;
    private readonly QuietButton _newSubgroupButton;
    private readonly Label _titleCaption;
    private readonly Label _kindCaption;
    private readonly Label _addressCaption;
    private readonly Label _subtitle;
    private readonly Label _helper;
    private readonly ComboBox _highlightList;
    private readonly QuietButton? _deleteButton;
    private string? _highlight;
    private string? _autoTitle;
    private bool _applyingTitle;
    private bool _makingGroup;
    private bool _uiReady;

    private BookmarkEditor(Palette theme, TabzDocument document, Bookmark? existing, string spaceId, string? groupId, string? subgroupId)
    {
        _theme = theme;
        _document = document;
        _editing = existing != null;
        Text = existing == null ? "Add Bookmark" : "Edit Bookmark";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        AutoScroll = false;
        ClientSize = new Size(520, 640);
        BackColor = theme.Page;
        Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point);
        _subtitle = Caption(theme, "Save a link to one of your groups.");
        _helper = Caption(theme, "Opens in your default browser.");
        _titleCaption = Caption(theme, "Title");
        _kindCaption = Caption(theme, "Link type");
        _addressCaption = Caption(theme, "URL");
        _highlightList = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        _highlightList.Items.Add("Not highlighted");
        foreach (var color in new[] { "blue", "red", "green", "yellow", "purple", "orange" })
            _highlightList.Items.Add(PaletteColors.Label(color));
        _highlightList.SelectedIndexChanged += (_, _) =>
        {
            _highlight = _highlightList.SelectedIndex <= 0 ? null : new[] { "blue", "red", "green", "yellow", "purple", "orange" }[_highlightList.SelectedIndex - 1];
        };
        _title = new TextField(theme, BookmarkCues.Title(BookmarkKind.Web));
        _kind = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        _kind.Items.AddRange(new object[] { "Website", "File", "Folder", "Email" });
        _url = new TextField(theme, BookmarkCues.Address(BookmarkKind.Web));
        _path = new TextField(theme, BookmarkCues.Address(BookmarkKind.File));
        _browse = new QuietButton { Label = "Browse", Theme = theme, Width = 96, Height = 34 };
        _email = new TextField(theme, BookmarkCues.Address(BookmarkKind.Email));
        _subject = new TextField(theme, "Subject");
        _body = new TextField(theme, "Message", multiline: true);
        _copy = new CheckBox { Text = "Show copy button", ForeColor = theme.Ink, BackColor = theme.Page, AutoSize = true };
        _space = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        _group = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        _subgroup = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        _newGroup = new TextField(theme, "New group name");
        _error = new Label
        {
            ForeColor = Color.FromArgb(176, 64, 80),
            BackColor = theme.Page,
            AutoSize = false,
            AutoEllipsis = false,
            UseMnemonic = false
        };
        var x = 18;
        foreach (var color in new[] { "none" }.Concat(PaletteColors.Highlights))
        {
            var swatch = new Swatch(theme, color) { Location = new Point(x, 0) };
            var chosen = color == "none" ? null : color;
            swatch.Click += (_, _) =>
            {
                _highlight = chosen;
                foreach (var item in _swatches) item.Selected = item.ColorName == (chosen ?? "none");
            };
            _swatches.Add(swatch);
            x += 30;
        }
        _kind.SelectedIndexChanged += (_, _) =>
        {
            if (!_uiReady) return;
            ApplyCues();
            ApplyAutoTitle();
            Reflow();
        };
        _space.SelectedIndexChanged += (_, _) => { if (_uiReady) FillGroups(); };
        _group.SelectedIndexChanged += (_, _) => { if (_uiReady) FillSubgroups(); };
        _browse.Click += (_, _) => Browse();
        _path.Box.TextChanged += (_, _) => ApplyAutoTitle();
        FillSpaces(spaceId);
        if (existing == null)
        {
            _kind.SelectedIndex = 0;
            _copy.Checked = false;
        }
        else
        {
            _title.Box.Text = existing.Title;
            _kind.SelectedIndex = existing.Kind switch
            {
                BookmarkKind.File => 1,
                BookmarkKind.Folder => 2,
                BookmarkKind.Email => 3,
                _ => 0
            };
            _url.Box.Text = existing.Url;
            _path.Box.Text = existing.Path;
            _email.Box.Text = existing.EmailTo;
            _subject.Box.Text = existing.EmailSubject;
            _body.Box.Text = existing.EmailBody;
            _copy.Checked = existing.ShowCopyButton;
            _highlight = existing.Highlight;
        }
        foreach (var swatch in _swatches)
            swatch.Selected = swatch.ColorName == (_highlight ?? "none");
        SelectGroup(groupId, subgroupId);
        _cancel = new QuietButton { Label = "Cancel", Theme = theme, DialogResult = DialogResult.Cancel, Width = 96, Height = 34 };
        _save = new QuietButton { Label = "Save", Primary = true, Outlined = true, ShowTick = true, Theme = theme, Width = 96, Height = 34 };
        _newGroupButton = new QuietButton { Label = "+ New group", Theme = theme, Width = 130, Height = 28 };
        _newSubgroupButton = new QuietButton { Label = "+ New subgroup", Theme = theme, Width = 140, Height = 28 };
        _deleteButton = null;
        if (_editing)
        {
            _deleteButton = new QuietButton { Label = "Delete", Theme = theme, Width = 96, Height = 34 };
            _deleteButton.Click += (_, _) =>
            {
                if (existing == null) return;
                Result = new BookmarkRequest { Bookmark = existing, SpaceId = CurrentSpace(), Delete = true };
                DialogResult = DialogResult.OK;
            };
        }
        _save.Click += (_, _) => Save(existing?.Id);
        _newGroupButton.Click += (_, _) =>
        {
            if (CreateGroup == null)
            {
                _makingGroup = !_makingGroup;
                Reflow();
                return;
            }
            var name = Prompts.Ask(this, _theme, "New group", "Group name");
            if (string.IsNullOrWhiteSpace(name)) return;
            CreateGroup(CurrentSpace(), name);
            FillGroups();
            if (_group.Items.Count > 0) _group.SelectedIndex = _group.Items.Count - 1;
        };
        _newSubgroupButton.Click += (_, _) =>
        {
            var groupId = CurrentGroup();
            if (string.IsNullOrEmpty(groupId))
            {
                _error.Text = "Choose a group first.";
                Reflow();
                return;
            }
            if (CreateSubgroup == null) return;
            var answer = Prompts.AskSubgroup(this, _theme);
            if (answer == null) return;
            CreateSubgroup(groupId, answer.Value.Name, answer.Value.Color);
            FillSubgroups();
            if (_subgroup.Items.Count > 1) _subgroup.SelectedIndex = _subgroup.Items.Count - 1;
        };
        Controls.AddRange(new Control[] { _subtitle, _helper, _titleCaption, _kindCaption, _addressCaption, _highlightList, _title, _kind, _url, _path, _browse, _email, _subject, _body, _copy, _space, _group, _subgroup, _newGroup, _error, _cancel, _save, _newGroupButton, _newSubgroupButton });
        foreach (var swatch in _swatches) Controls.Add(swatch);
        if (_deleteButton != null) Controls.Add(_deleteButton);
        AcceptButton = _save;
        CancelButton = _cancel;
        AppIcons.Apply(this);
        _uiReady = true;
        Shown += (_, _) => Reflow();
        Reflow();
    }

    public BookmarkRequest? Result { get; private set; }

    public Action<string, string>? CreateGroup { get; set; }
    public Action<string, string, string>? CreateSubgroup { get; set; }

    public static BookmarkRequest? Show(IWin32Window owner, Palette theme, TabzDocument document, Bookmark? existing, string spaceId, string? groupId, string? subgroupId, Action<string, string>? createGroup = null, Action<string, string, string>? createSubgroup = null)
    {
        using var editor = new BookmarkEditor(theme, document, existing, spaceId, groupId, subgroupId);
        editor.CreateGroup = createGroup;
        editor.CreateSubgroup = createSubgroup;
        return editor.ShowDialog(owner) == DialogResult.OK ? editor.Result : null;
    }

    private static Label Caption(Palette theme, string text) => new()
    {
        Text = text,
        AutoSize = false,
        Height = 18,
        ForeColor = theme.Muted,
        BackColor = theme.Page
    };

    private void Save(string? id)
    {
        var draft = new Bookmark
        {
            Id = id ?? "",
            Title = _title.Box.Text,
            Kind = Kind() == BookmarkKind.File && Directory.Exists(_path.Box.Text) ? BookmarkKind.Folder : Kind(),
            Url = _url.Box.Text,
            Path = _path.Box.Text,
            EmailTo = _email.Box.Text,
            EmailSubject = _subject.Box.Text,
            EmailBody = _body.Box.Text,
            Highlight = _highlight,
            ShowCopyButton = _copy.Checked
        };
        var error = BookmarkRules.Validate(draft);
        if (error != null)
        {
            _error.Text = error;
            Reflow();
            return;
        }
        _error.Text = "";
        var newName = _makingGroup ? _newGroup.Box.Text.Trim() : "";
        Result = new BookmarkRequest
        {
            Bookmark = draft,
            SpaceId = CurrentSpace(),
            GroupId = newName.Length > 0 ? null : CurrentGroup(),
            SubgroupId = newName.Length > 0 ? null : CurrentSubgroup(),
            NewGroupName = newName.Length > 0 ? newName : null
        };
        DialogResult = DialogResult.OK;
    }

    private BookmarkKind Kind() => _kind.SelectedIndex switch
    {
        1 => BookmarkKind.File,
        2 => BookmarkKind.Folder,
        3 => BookmarkKind.Email,
        _ => BookmarkKind.Web
    };

    private void ApplyCues()
    {
        var kind = Kind();
        _title.SetCue(BookmarkCues.Title(kind));
        _url.SetCue(BookmarkCues.Address(BookmarkKind.Web));
        _path.SetCue(BookmarkCues.Address(kind == BookmarkKind.Folder ? BookmarkKind.Folder : BookmarkKind.File));
        _email.SetCue(BookmarkCues.Address(BookmarkKind.Email));
    }

    private void ApplyAutoTitle()
    {
        if (_applyingTitle || !_uiReady) return;
        var kind = TitleFill.KindForPath(Kind(), _path.Box.Text);
        var path = _path.Box.Text.Trim().Trim('"');
        if (kind == BookmarkKind.File && path.Length > 0 && Directory.Exists(path))
            kind = BookmarkKind.Folder;
        var decision = TitleFill.Decide(_title.Box.Text, _autoTitle, path, kind);
        if (!decision.Replace) return;
        _applyingTitle = true;
        _autoTitle = decision.Title.Length == 0 ? null : decision.Title;
        _title.Box.Text = decision.Title;
        _applyingTitle = false;
    }

    private void Browse()
    {
        if (Kind() == BookmarkKind.Folder)
        {
            using var dialog = new FolderBrowserDialog { Description = "Choose a folder", UseDescriptionForTitle = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) _path.Box.Text = dialog.SelectedPath;
            return;
        }
        using var files = new OpenFileDialog
        {
            Title = "Choose a file",
            DereferenceLinks = FilePickerPolicy.DereferenceLinks,
            ValidateNames = FilePickerPolicy.ValidateNames,
            CheckFileExists = FilePickerPolicy.CheckFileExists
        };
        if (files.ShowDialog(this) == DialogResult.OK) _path.Box.Text = files.FileName;
    }

    private void FillSpaces(string selected)
    {
        _space.Items.Clear();
        foreach (var space in _document.Spaces)
            _space.Items.Add(new Choice(space.Id, space.Name));
        Select(_space, selected);
        FillGroups();
    }

    private void FillGroups()
    {
        var previous = CurrentGroup();
        _group.Items.Clear();
        var space = _document.Spaces.FirstOrDefault(s => s.Id == CurrentSpace());
        if (space != null)
        {
            foreach (var group in space.Groups)
                _group.Items.Add(new Choice(group.Id, group.Name));
        }
        if (_group.Items.Count > 0) Select(_group, previous);
        FillSubgroups();
    }

    private void FillSubgroups()
    {
        var previous = CurrentSubgroup();
        _subgroup.Items.Clear();
        _subgroup.Items.Add(new Choice("", "(No subgroup)"));
        var group = FindGroup(CurrentGroup());
        if (group != null)
        {
            foreach (var subgroup in group.Subgroups)
                _subgroup.Items.Add(new Choice(subgroup.Id, subgroup.Name));
        }
        Select(_subgroup, string.IsNullOrEmpty(previous) ? "" : previous);
    }

    private void SelectGroup(string? groupId, string? subgroupId)
    {
        if (!string.IsNullOrEmpty(groupId))
        {
            var hit = _document.Spaces.SelectMany(s => s.Groups.Select(g => (s, g))).FirstOrDefault(x => x.g.Id == groupId);
            if (hit.s != null)
            {
                Select(_space, hit.s.Id);
                FillGroups();
                Select(_group, groupId);
                FillSubgroups();
            }
        }
        if (subgroupId != null) Select(_subgroup, subgroupId);
    }

    private static void Select(ComboBox box, string? id)
    {
        for (var i = 0; i < box.Items.Count; i++)
        {
            if (box.Items[i] is Choice choice && choice.Id == (id ?? ""))
            {
                box.SelectedIndex = i;
                return;
            }
        }
        if (box.Items.Count > 0 && box.SelectedIndex < 0) box.SelectedIndex = 0;
    }

    private string CurrentSpace() => (_space.SelectedItem as Choice)?.Id ?? "";
    private string? CurrentGroup() => (_group.SelectedItem as Choice)?.Id;
    private string? CurrentSubgroup()
    {
        var id = (_subgroup.SelectedItem as Choice)?.Id;
        return string.IsNullOrEmpty(id) ? null : id;
    }

    private Group? FindGroup(string? id) =>
        _document.Spaces.SelectMany(s => s.Groups).FirstOrDefault(g => g.Id == id);

    private void Reflow()
    {
        if (!_uiReady) return;
        var scale = Math.Max(1f, DeviceDpi / 96f);
        var kind = Kind();
        var field = kind switch
        {
            BookmarkKind.Email => DialogField.Email,
            BookmarkKind.File or BookmarkKind.Folder => DialogField.File,
            _ => DialogField.Website
        };
        var width = Math.Max(320, (int)Math.Round(520 * scale));
        var slots = BookmarkDialogLayout.Measure(scale, width, field, string.IsNullOrWhiteSpace(_error.Text) ? null : _error.Text);
        var map = slots.ToDictionary(slot => slot.Name, slot => slot.Bounds);
        void Put(Control control, string name, bool show)
        {
            if (show && map.TryGetValue(name, out var bounds))
            {
                control.Visible = true;
                control.Bounds = new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height);
            }
            else
            {
                control.Visible = false;
                control.Location = new Point(-2000, -2000);
            }
        }
        _addressCaption.Text = kind switch
        {
            BookmarkKind.Email => "Email",
            BookmarkKind.Folder => "Folder",
            BookmarkKind.File => "File",
            _ => "URL"
        };
        ApplyCues();
        _helper.Text = kind switch
        {
            BookmarkKind.Email => "Opens in your mail app.",
            BookmarkKind.File or BookmarkKind.Folder => "Opens directly on Windows.",
            _ => "Opens in your default browser."
        };
        _save.Label = _editing ? "Save Bookmark" : "Create Bookmark";
        _newGroupButton.Label = "+";
        _newSubgroupButton.Label = "+";
        Text = _editing ? "Edit Bookmark" : "Add Bookmark";
        Put(_error, "error", !string.IsNullOrWhiteSpace(_error.Text));
        Put(_subtitle, "subtitle", true);
        Put(_kindCaption, "kindLabel", true);
        Put(_kind, "segment", true);
        Put(_addressCaption, "addressLabel", true);
        Put(_url, "address", field == DialogField.Website);
        Put(_path, "address", field == DialogField.File);
        Put(_browse, "browse", field == DialogField.File);
        Put(_email, "address", field == DialogField.Email);
        Put(_helper, "helper", true);
        Put(_subject, "subject", field == DialogField.Email);
        Put(_body, "body", field == DialogField.Email);
        Put(_titleCaption, "titleLabel", true);
        Put(_title, "title", true);
        for (var i = 0; i < _swatches.Count; i++)
            _swatches[i].Visible = false;
        var colors = new[] { "blue", "red", "green", "yellow", "purple", "orange" };
        var selected = Array.IndexOf(colors, _highlight ?? "");
        if (_highlightList.SelectedIndex != selected + (selected < 0 ? 1 : 1) && _highlightList.Items.Count > 0 && !_highlightList.Focused)
            _highlightList.SelectedIndex = selected < 0 ? 0 : selected + 1;
        Put(_highlightList, "highlight", true);
        Put(_copy, "copy", true);
        Put(_space, "space", true);
        Put(_group, "group", true);
        Put(_newGroupButton, "newGroup", true);
        Put(_subgroup, "subgroup", true);
        Put(_newSubgroupButton, "newSubgroup", true);
        _newGroup.Visible = false;
        _cancel.Visible = false;
        Put(_save, "save", true);
        if (_deleteButton != null && map.TryGetValue("cancel", out var cancel))
        {
            _deleteButton.Visible = true;
            _deleteButton.SetBounds(Math.Max(12, cancel.Left - cancel.Width - 8), cancel.Top, cancel.Width, cancel.Height);
        }
        var bottom = slots.Max(slot => slot.Bounds.Bottom) + (int)Math.Round(20 * scale);
        ClientSize = new Size(width, bottom);
    }

    private sealed record Choice(string Id, string Label)
    {
        public override string ToString() => Label;
    }
}

internal sealed class GroupEditor : Form
{
    public (string SpaceId, string Name, string? Subgroup, string Dot)? Answer { get; private set; }

    private GroupEditor(Palette theme, TabzDocument document, string spaceId, string? existingName = null, string? existingColor = null)
    {
        Text = "Add Group";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = theme.Page;
        Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point);
        AppIcons.Apply(this);
        var subtitle = new Label { Text = "Create a group to organize related bookmarks.", ForeColor = theme.Muted, BackColor = theme.Page };
        var spaceLabel = new Label { Text = "Space", ForeColor = theme.Muted, BackColor = theme.Page };
        var space = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        foreach (var item in document.Spaces) space.Items.Add(new Opt(item.Id, item.Name));
        var nameLabel = new Label { Text = "Group name", ForeColor = theme.Muted, BackColor = theme.Page };
        var name = new TextField(theme, "Development");
        var subLabel = new Label { Text = "Initial subgroup (optional)", ForeColor = theme.Muted, BackColor = theme.Page };
        var subgroup = new TextField(theme, "Optional");
        var dots = new FlowLayoutPanel { BackColor = theme.Page, Height = 28 };
        var chosen = string.IsNullOrWhiteSpace(existingColor) ? "blue" : existingColor;
        if (!string.IsNullOrEmpty(existingName)) name.Box.Text = existingName;
        foreach (var color in PaletteColors.GroupSwatches)
        {
            var swatch = new Swatch(theme, color) { Width = 22, Height = 22, Selected = string.Equals(color, chosen, StringComparison.OrdinalIgnoreCase) };
            var pick = color;
            swatch.Click += (_, _) =>
            {
                chosen = pick;
                foreach (var item in dots.Controls.OfType<Swatch>())
                    item.Selected = item.ColorName == pick;
            };
            dots.Controls.Add(swatch);
        }
        var editing = !string.IsNullOrEmpty(existingName);
        if (editing)
        {
            Text = "Edit Group";
            spaceLabel.Visible = false;
            space.Visible = false;
            subLabel.Visible = false;
            subgroup.Visible = false;
        }
        var save = new QuietButton { Label = editing ? "Save Group" : "Create Group", Theme = theme, Primary = true };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(name.Box.Text)) return;
            Answer = ((space.SelectedItem as Opt)?.Id ?? spaceId, name.Box.Text.Trim(), string.IsNullOrWhiteSpace(subgroup.Box.Text) ? null : subgroup.Box.Text.Trim(), chosen);
            DialogResult = DialogResult.OK;
        };
        Controls.AddRange(new Control[] { subtitle, spaceLabel, space, nameLabel, name, subLabel, subgroup, dots, save });
        void Place()
        {
            var scale = Math.Max(1f, DeviceDpi / 96f);
            var width = (int)Math.Round(460 * scale);
            var slots = GroupDialogLayout.Measure(scale, width);
            void Put(Control control, string key)
            {
                var slot = slots.First(item => item.Name == key).Bounds;
                control.Bounds = new Rectangle(slot.X, slot.Y, slot.Width, slot.Height);
            }
            Put(subtitle, "subtitle");
            Put(spaceLabel, "spaceLabel");
            Put(space, "space");
            Put(nameLabel, "nameLabel");
            Put(name, "name");
            Put(subLabel, "subLabel");
            Put(subgroup, "subgroup");
            Put(dots, "dots");
            Put(save, "save");
            if (editing)
            {
                spaceLabel.Visible = false;
                space.Visible = false;
                subLabel.Visible = false;
                subgroup.Visible = false;
                dots.Visible = true;
            }
            ClientSize = new Size(width, save.Bottom + (int)Math.Round(20 * scale));
        }
        Shown += (_, _) => Place();
        Place();
        if (space.Items.Count > 0)
        {
            var index = 0;
            for (var i = 0; i < space.Items.Count; i++)
                if ((space.Items[i] as Opt)?.Id == spaceId) index = i;
            space.SelectedIndex = index;
        }
    }

    public static (string Name, string Color)? Edit(IWin32Window owner, Palette theme, string name, string color)
    {
        using var form = new GroupEditor(theme, new TabzDocument { Spaces = new List<Space> { new() { Id = "s", Name = "Space" } } }, "s", name, color);
        return form.ShowDialog(owner) == DialogResult.OK ? (form.Answer!.Value.Name, form.Answer.Value.Dot) : null;
    }

    public static (string SpaceId, string Name, string? Subgroup, string Dot)? Show(IWin32Window owner, Palette theme, TabzDocument document, string spaceId)
    {
        using var form = new GroupEditor(theme, document, spaceId);
        return form.ShowDialog(owner) == DialogResult.OK ? form.Answer : null;
    }

    private sealed record Opt(string Id, string Label)
    {
        public override string ToString() => Label;
    }
}
