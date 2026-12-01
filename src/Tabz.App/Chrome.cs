namespace Tabz.App;

internal sealed class SpaceChip : QuietButton
{
    private Point? _down;
    private bool _dragged;
    public string SpaceId { get; set; } = "";
    public bool IsMainSpace { get; set; }
    public event Action<SpaceChip, Point>? MenuRequested;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _down = e.Location;
            _dragged = false;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_down is Point start && e.Button == MouseButtons.Left && !_dragged
            && DragMetrics.Passed(e.X - start.X, e.Y - start.Y))
        {
            _dragged = true;
            _down = null;
            Payload.Start(this, "space", SpaceId);
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
            MenuRequested?.Invoke(this, e.Location);
        base.OnMouseUp(e);
    }

    protected override void OnClick(EventArgs e)
    {
        if (_dragged)
        {
            _dragged = false;
            return;
        }
        base.OnClick(e);
    }
}

internal sealed class SpaceStrip : Panel
{
    public event Action<string>? SpaceSelected;
    public event Action? AddSpace;
    public event Action<string>? RenameSpace;
    public event Action<string>? DeleteSpace;
    public event Action<string, int>? ReorderSpace;
    public event Action<string, string>? MoveGroupToSpace;

    private Palette? _theme;

    public SpaceStrip()
    {
        Height = 34;
        AllowDrop = true;
        AutoScroll = true;
    }

    public void Render(TabzDocument document, Palette theme)
    {
        _theme = theme;
        BackColor = theme.Page;
        while (Controls.Count > 0)
        {
            var child = Controls[0];
            Controls.RemoveAt(0);
            child.Dispose();
        }
        var x = 0;
        var index = 0;
        foreach (var space in document.Spaces)
        {
            var active = space.Id == document.ActiveSpaceId;
            var chip = new SpaceChip
            {
                Label = space.Name,
                Theme = theme,
                Active = active,
                Flat = true,
                Soft = true,
                QuietText = !active,
                Height = 30,
                Width = Math.Max(48, Ui.Measure(space.Name, theme.Ui) + 22),
                Location = new Point(x, 2),
                SpaceId = space.Id,
                IsMainSpace = space.IsMain
            };
            var id = space.Id;
            chip.Click += (_, _) => SpaceSelected?.Invoke(id);
            chip.MenuRequested += (sender, point) =>
            {
                Menus.Space(sender, point, space, theme, () => RenameSpace?.Invoke(id), space.IsMain ? null : () => DeleteSpace?.Invoke(id));
            };
            Controls.Add(chip);
            x += chip.Width + 6;
            index++;
        }
        var plus = new QuietButton
        {
            Icon = IconKind.Plus,
            Theme = theme,
            Flat = true,
            Width = 30,
            Height = 30,
            Location = new Point(x, 2)
        };
        plus.Click += (_, _) => AddSpace?.Invoke();
        Controls.Add(plus);
        AutoScrollMinSize = new Size(plus.Right + 8, 0);
        _ = index;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        if (Payload.TryRead(e, out var payload) && payload.Kind is "space" or "group")
            e.Effect = DragDropEffects.Move;
        else e.Effect = DragDropEffects.None;
        base.OnDragOver(e);
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        if (!Payload.TryRead(e, out var payload) || _theme == null) return;
        var local = PointToClient(new Point(e.X, e.Y));
        var chips = Controls.OfType<SpaceChip>().ToList();
        var index = chips.Count;
        SpaceChip? target = null;
        for (var i = 0; i < chips.Count; i++)
        {
            if (!chips[i].Bounds.Contains(local) && local.X >= chips[i].Right) continue;
            if (local.X < chips[i].Right)
            {
                target = chips[i];
                index = i + (local.X > chips[i].Left + chips[i].Width / 2 ? 1 : 0);
                break;
            }
        }
        if (payload.Kind == "space") ReorderSpace?.Invoke(payload.A, index);
        else if (payload.Kind == "group" && target != null) MoveGroupToSpace?.Invoke(payload.B, target.SpaceId);
        base.OnDragDrop(e);
    }
}

internal sealed class TopBar : Panel
{
    private readonly QuietButton _sidebar = new() { Icon = IconKind.Sidebar, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _collapse = new() { Icon = IconKind.ChevronUp, Width = 32, Height = 32, Flat = true };
    private readonly QuietButton _scrollLeft = new() { Label = "<", Width = 22, Height = 30, Flat = true };
    private readonly QuietButton _scrollRight = new() { Label = ">", Width = 22, Height = 30, Flat = true };
    private readonly SpaceStrip _spaces = new();
    private readonly Panel _search = new() { Height = 32 };
    private readonly TextBox _query = new() { BorderStyle = BorderStyle.None };
    private readonly QuietButton _clear = new() { Label = "×", Width = 22, Height = 22, Flat = true };
    private readonly QuietButton _view = new() { Icon = IconKind.Bookmark, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _edit = new() { Icon = IconKind.Pencil, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _reorder = new() { Icon = IconKind.Hand, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _bulk = new() { Icon = IconKind.Check, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _lock = new() { Icon = IconKind.Unlock, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _themeButton = new() { Icon = IconKind.Sun, Width = 32, Height = 32, Flat = true };
    private readonly QuietButton _style = new() { Icon = IconKind.Palette, Width = 32, Height = 32, Flat = true };
    private readonly QuietButton _data = new() { Icon = IconKind.Folder, Width = 32, Height = 32, Flat = true };
    private readonly QuietButton _create = new() { Icon = IconKind.Plus, Width = 36, Height = 36, Primary = true };
    private readonly ToolTip _tips = new() { InitialDelay = 400 };
    private Palette? _theme;
    private bool _quiet;
    private bool _arrows;

    public TopBar()
    {
        Height = 64;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        _search.Controls.Add(_query);
        _search.Controls.Add(_clear);
        Controls.AddRange(new Control[]
        {
            _sidebar, _collapse, _scrollLeft, _spaces, _scrollRight, _search,
            _view, _edit, _reorder, _bulk, _lock, _themeButton, _style, _data, _create
        });
        _sidebar.Click += (_, _) => ToggleLayout?.Invoke();
        _collapse.Click += (_, _) => ToggleFold?.Invoke();
        _scrollLeft.Click += (_, _) => NudgeSpaces(-140);
        _scrollRight.Click += (_, _) => NudgeSpaces(140);
        _view.Click += (_, _) => ModePicked?.Invoke(WorkMode.View);
        _edit.Click += (_, _) => ModePicked?.Invoke(WorkMode.Edit);
        _reorder.Click += (_, _) => ModePicked?.Invoke(WorkMode.Reorder);
        _bulk.Click += (_, _) => ModePicked?.Invoke(WorkMode.Bulk);
        _lock.Click += (_, _) => ToggleLock?.Invoke();
        _themeButton.Click += (_, _) => CycleTheme?.Invoke();
        _style.Click += (_, _) => OpenStyle?.Invoke();
        _data.Click += (_, _) => OpenData?.Invoke();
        _create.Click += (_, _) => OpenCreate?.Invoke();
        _query.TextChanged += (_, _) =>
        {
            _clear.Visible = _query.TextLength > 0;
            if (!_quiet) QueryChanged?.Invoke(_query.Text);
        };
        _clear.Click += (_, _) =>
        {
            _query.Clear();
            QueryDismissed?.Invoke();
        };
        _spaces.SpaceSelected += id => SpaceSelected?.Invoke(id);
        _spaces.AddSpace += () => AddSpace?.Invoke();
        _spaces.RenameSpace += id => RenameSpace?.Invoke(id);
        _spaces.DeleteSpace += id => DeleteSpace?.Invoke(id);
        _spaces.ReorderSpace += (id, index) => ReorderSpace?.Invoke(id, index);
        _spaces.MoveGroupToSpace += (group, space) => MoveGroupToSpace?.Invoke(group, space);
        _tips.SetToolTip(_sidebar, "Board or sidebar");
        _tips.SetToolTip(_collapse, "Collapse or expand all");
        _tips.SetToolTip(_view, "View");
        _tips.SetToolTip(_edit, "Edit");
        _tips.SetToolTip(_reorder, "Reorder");
        _tips.SetToolTip(_bulk, "Bulk select");
        _tips.SetToolTip(_lock, "Lock the current mode");
        _tips.SetToolTip(_themeButton, "System, light, or dark");
        _tips.SetToolTip(_style, "Styling");
        _tips.SetToolTip(_data, "Import and backup");
        _tips.SetToolTip(_create, "Create");
        _tips.SetToolTip(_clear, "Clear search");
    }

    public event Action<string>? SpaceSelected;
    public event Action? AddSpace;
    public event Action<string>? RenameSpace;
    public event Action<string>? DeleteSpace;
    public event Action<string, int>? ReorderSpace;
    public event Action<string, string>? MoveGroupToSpace;
    public event Action? ToggleFold;
    public event Action? ToggleLayout;
    public event Action<WorkMode>? ModePicked;
    public event Action? ToggleLock;
    public event Action<string>? QueryChanged;
    public event Action? QueryDismissed;
    public event Action? CycleTheme;
    public event Action? OpenStyle;
    public event Action? OpenData;
    public event Action? OpenCreate;

    public bool SearchHasFocus => _query.Focused || _query.ContainsFocus;

    public void FocusSearch()
    {
        _query.Focus();
        _query.SelectAll();
    }

    public void ClearSearch()
    {
        _quiet = true;
        _query.Clear();
        _quiet = false;
        _clear.Visible = false;
    }

    public void Render(Library library, Palette theme, WorkSession session, string query)
    {
        _theme = theme;
        BackColor = theme.Page;
        var space = library.Document.Spaces.FirstOrDefault(s => s.Id == library.Document.ActiveSpaceId);
        var collapsed = space?.Folded == true || (space != null && space.Groups.Count > 0 && space.Groups.All(g => g.Collapsed));
        Apply(theme, _sidebar, _collapse, _scrollLeft, _scrollRight, _clear, _view, _edit, _reorder, _bulk, _lock, _themeButton, _style, _data);
        _create.Theme = theme;
        _sidebar.Active = library.Document.Settings.Layout == DesktopLayout.Sidebar;
        _collapse.Icon = collapsed ? IconKind.ChevronDown : IconKind.ChevronUp;
        _view.Active = session.Mode == WorkMode.View;
        _edit.Active = session.Mode == WorkMode.Edit;
        _reorder.Active = session.Mode == WorkMode.Reorder;
        _bulk.Active = session.Mode == WorkMode.Bulk;
        _lock.Icon = session.Locked ? IconKind.Lock : IconKind.Unlock;
        _lock.Active = session.Locked;
        _themeButton.Icon = library.Document.Appearance.Theme switch
        {
            ThemeMode.Light => IconKind.Sun,
            ThemeMode.Dark => IconKind.Palette,
            _ => IconKind.Settings
        };
        _search.BackColor = theme.Input;
        _query.BackColor = theme.Input;
        _query.ForeColor = theme.Ink;
        _query.Font = theme.Ui;
        Native.Cue(_query, "Search bookmarks...    Ctrl+K");
        _quiet = true;
        if (_query.Text != query) _query.Text = query;
        _quiet = false;
        _clear.Visible = _query.TextLength > 0;
        _spaces.Render(library.Document, theme);
        PerformLayout();
        Invalidate();
    }

    private static void Apply(Palette theme, params QuietButton[] buttons)
    {
        foreach (var button in buttons) button.Theme = theme;
    }

    private void NudgeSpaces(int delta)
    {
        var origin = _spaces.AutoScrollPosition;
        _spaces.AutoScrollPosition = new Point(Math.Max(0, -origin.X + delta), 0);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        var y = 16;
        var right = Width - 16;
        _create.SetBounds(right - 36, y - 2, 36, 36);
        _data.SetBounds(_create.Left - 40, y, 32, 32);
        _style.SetBounds(_data.Left - 36, y, 32, 32);
        _themeButton.SetBounds(_style.Left - 36, y, 32, 32);
        _lock.SetBounds(_themeButton.Left - 40, y, 32, 32);
        _bulk.SetBounds(_lock.Left - 34, y, 32, 32);
        _reorder.SetBounds(_bulk.Left - 34, y, 32, 32);
        _edit.SetBounds(_reorder.Left - 34, y, 32, 32);
        _view.SetBounds(_edit.Left - 34, y, 32, 32);
        _search.SetBounds(_view.Left - 228, y, 216, 32);
        _query.SetBounds(28, 8, _search.Width - 56, 18);
        _clear.SetBounds(_search.Width - 26, 5, 22, 22);
        _sidebar.SetBounds(100, y, 32, 32);
        _collapse.SetBounds(136, y, 32, 32);
        var spaceLeft = 176;
        var spaceRight = _search.Left - 8;
        _arrows = _spaces.AutoScrollMinSize.Width > Math.Max(80, spaceRight - spaceLeft);
        _scrollLeft.Visible = _arrows;
        _scrollRight.Visible = _arrows;
        if (_arrows)
        {
            _scrollLeft.SetBounds(spaceLeft, y + 1, 22, 30);
            _scrollRight.SetBounds(spaceRight - 22, y + 1, 22, 30);
            _spaces.SetBounds(_scrollLeft.Right + 4, 15, Math.Max(40, _scrollRight.Left - _scrollLeft.Right - 8), 34);
        }
        else
            _spaces.SetBounds(spaceLeft, 15, Math.Max(40, spaceRight - spaceLeft), 34);
        base.OnLayout(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = _theme;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(theme?.Page ?? Color.White);
        if (theme == null) return;
        if (AppIcons.Logo != null)
            g.DrawImage(AppIcons.Logo, new Rectangle(16, 16, 32, 32));
        else
            Icons.Draw(g, new Rectangle(16, 18, 24, 24), IconKind.Bookmark, theme.Ink, 1.4f);
        TextRenderer.DrawText(g, "tabz", theme.Strong, new Rectangle(52, 0, 46, Height), theme.Ink, Ui.TextFlags);
        var search = _search.Bounds;
        using var box = Geo.Round(new RectangleF(search.X, search.Y, search.Width, search.Height), 16);
        using var border = new Pen(theme.Line);
        g.DrawPath(border, box);
        Icons.Draw(g, new Rectangle(search.X + 8, search.Y + 8, 16, 16), IconKind.Search, theme.Faint, 1.3f);
        var modes = Rectangle.Union(_view.Bounds, _lock.Bounds);
        modes.Inflate(4, 4);
        using var pill = Geo.Round(modes, 18);
        using var wash = new SolidBrush(Color.FromArgb(theme.Dark ? 36 : 18, theme.Ink));
        g.FillPath(wash, pill);
    }
}

internal sealed class ToastBar : Control
{
    private Rectangle _undo;
    private Rectangle _redo;
    public string Message { get; set; } = "";
    public bool CanUndo { get; set; }
    public bool CanRedo { get; set; }
    public Palette? Theme { get; set; }
    public event Action? UndoClicked;
    public event Action? RedoClicked;

    public ToastBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        Height = 44;
        Visible = false;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_undo.Contains(e.Location) && CanUndo) UndoClicked?.Invoke();
        else if (_redo.Contains(e.Location) && CanRedo) RedoClicked?.Invoke();
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = Theme;
        if (theme == null) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? theme.Page);
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Geo.Round(rect, 10);
        using var fill = new SolidBrush(theme.Toast);
        using var pen = new Pen(theme.Dark ? theme.Line : theme.Toast);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
        var right = Width - 16;
        _redo = Rectangle.Empty;
        _undo = Rectangle.Empty;
        if (CanRedo)
        {
            _redo = new Rectangle(right - 52, 0, 52, Height);
            TextRenderer.DrawText(g, "Redo", theme.Ui, _redo, theme.ToastText, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            right -= 56;
        }
        if (CanUndo)
        {
            _undo = new Rectangle(right - 52, 0, 52, Height);
            TextRenderer.DrawText(g, "Undo", theme.Ui, _undo, theme.ToastText, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            right -= 56;
        }
        TextRenderer.DrawText(g, Message, theme.Ui, new Rectangle(16, 0, Math.Max(20, right - 16), Height), theme.ToastText, Ui.TextFlags);
    }
}
