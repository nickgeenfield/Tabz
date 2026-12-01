namespace Tabz.App;

internal sealed class TextField : Panel
{
    public TextBox Box { get; }

    public TextField(Palette theme, string cue, bool multiline = false)
    {
        Height = multiline ? 72 : 34;
        BackColor = theme.Input;
        Padding = new Padding(8, multiline ? 6 : 7, 8, 4);
        Box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Dock = DockStyle.Fill,
            BackColor = theme.Input,
            ForeColor = theme.Ink,
            Multiline = multiline,
            ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None
        };
        Controls.Add(Box);
        Native.Cue(Box, cue);
    }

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
        form.Shown += (_, _) => field.Box.SelectAll();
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
        using var ring = new Pen(_theme.Ink, 1.4f);
        g.DrawEllipse(ring, 0.5f, 0.5f, 20, 20);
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
    private readonly QuietButton? _deleteButton;
    private string? _highlight;
    private bool _makingGroup;
    private bool _uiReady;

    private BookmarkEditor(Palette theme, TabzDocument document, Bookmark? existing, string spaceId, string? groupId, string? subgroupId)
    {
        _theme = theme;
        _document = document;
        _editing = existing != null;
        Text = existing == null ? "New bookmark" : "Edit bookmark";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        AutoScroll = true;
        ClientSize = new Size(500, 680);
        BackColor = theme.Page;
        Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point);
        _titleCaption = Caption(theme, "Title");
        _kindCaption = Caption(theme, "Link type");
        _addressCaption = Caption(theme, "Address");
        _title = new TextField(theme, "Gmail");
        _kind = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        _kind.Items.AddRange(new object[] { "Website", "File", "Folder", "Email" });
        _url = new TextField(theme, "https://");
        _path = new TextField(theme, @"C:\Folder\file");
        _browse = new QuietButton { Label = "Browse", Theme = theme, Width = 96, Height = 34 };
        _email = new TextField(theme, "name@example.com");
        _subject = new TextField(theme, "Subject");
        _body = new TextField(theme, "Message", multiline: true);
        _copy = new CheckBox { Text = "Show copy button", ForeColor = theme.Ink, BackColor = theme.Page, AutoSize = true };
        _space = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        _group = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        _subgroup = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        _newGroup = new TextField(theme, "New group name");
        _error = new Label { ForeColor = Color.FromArgb(176, 64, 80), AutoSize = false, Height = 32 };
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
        _kind.SelectedIndexChanged += (_, _) => { if (_uiReady) Reflow(); };
        _space.SelectedIndexChanged += (_, _) => { if (_uiReady) FillGroups(); };
        _group.SelectedIndexChanged += (_, _) => { if (_uiReady) FillSubgroups(); };
        _browse.Click += (_, _) => Browse();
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
        _save = new QuietButton { Label = "Save", Primary = true, Theme = theme, Width = 96, Height = 34 };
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
                return;
            }
            if (CreateSubgroup == null) return;
            var answer = Prompts.AskSubgroup(this, _theme);
            if (answer == null) return;
            CreateSubgroup(groupId, answer.Value.Name, answer.Value.Color);
            FillSubgroups();
            if (_subgroup.Items.Count > 1) _subgroup.SelectedIndex = _subgroup.Items.Count - 1;
        };
        Controls.AddRange(new Control[] { _titleCaption, _kindCaption, _addressCaption, _title, _kind, _url, _path, _browse, _email, _subject, _body, _copy, _space, _group, _subgroup, _newGroup, _error, _cancel, _save, _newGroupButton, _newSubgroupButton });
        foreach (var swatch in _swatches) Controls.Add(swatch);
        if (_deleteButton != null) Controls.Add(_deleteButton);
        AcceptButton = _save;
        CancelButton = _cancel;
        AppIcons.Apply(this);
        _uiReady = true;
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
            Kind = Kind(),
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
            return;
        }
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
        var y = 16;
        Place(_titleCaption, 18, y, 444, 18); y += 20;
        Place(_title, 18, y, 460, 36); y += 48;
        Place(_kindCaption, 18, y, 444, 18); y += 20;
        Place(_kind, 18, y, 220, 28); y += 44;
        var kind = Kind();
        _url.Visible = kind == BookmarkKind.Web;
        _path.Visible = kind is BookmarkKind.File or BookmarkKind.Folder;
        _browse.Visible = _path.Visible;
        _email.Visible = kind == BookmarkKind.Email;
        _subject.Visible = kind == BookmarkKind.Email;
        _body.Visible = kind == BookmarkKind.Email;
        _addressCaption.Visible = _url.Visible || _path.Visible || _email.Visible;
        _addressCaption.Text = kind switch
        {
            BookmarkKind.Email => "Email",
            BookmarkKind.File or BookmarkKind.Folder => "File or folder",
            _ => "Website"
        };
        if (_addressCaption.Visible) { Place(_addressCaption, 18, y, 444, 18); y += 20; }
        if (_url.Visible) { Place(_url, 18, y, 460, 36); y += 48; }
        if (_path.Visible)
        {
            Place(_path, 18, y, 350, 36);
            _browse.SetBounds(376, y, 102, 36);
            y += 48;
        }
        if (_email.Visible)
        {
            Place(_email, 18, y, 444, 34); y += 40;
            Place(_subject, 18, y, 444, 34); y += 40;
            Place(_body, 18, y, 444, 72); y += 80;
        }
        var sx = 18;
        foreach (var swatch in _swatches)
        {
            swatch.SetBounds(sx, y, 22, 22);
            sx += 30;
        }
        y += 36;
        _copy.SetBounds(18, y, 220, 24); y += 34;
        Place(_space, 18, y, 210, 28);
        Place(_group, 240, y, 200, 28);
        _newGroupButton.SetBounds(448, y, 130, 28); y += 40;
        _newGroup.Visible = _makingGroup;
        _subgroup.Visible = !_makingGroup;
        _newSubgroupButton.Visible = !_makingGroup;
        if (_makingGroup) { Place(_newGroup, 18, y, 460, 36); y += 48; }
        else
        {
            Place(_subgroup, 18, y, 300, 28);
            _newSubgroupButton.SetBounds(326, y, 140, 28);
            y += 40;
        }
        _error.SetBounds(18, y, 444, 32); y += 36;
        _cancel.SetBounds(260, y, 96, 34);
        _save.SetBounds(366, y, 96, 34);
        _newGroupButton.SetBounds(18, y, 110, 34);
        _deleteButton?.SetBounds(136, y, 96, 34);
        ClientSize = new Size(500, Math.Min(760, y + 64));
    }

    private static void Place(Control control, int x, int y, int w, int h) => control.SetBounds(x, y, w, h);

    private sealed record Choice(string Id, string Label)
    {
        public override string ToString() => Label;
    }
}
