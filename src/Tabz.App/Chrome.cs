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
        if (IsDisposed) return;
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
    public event Action? AddSubgroup;
    public event Action<string, int>? ReorderSpace;
    public event Action<string, string>? MoveGroupToSpace;

    private Palette? _theme;
    private TabzDocument? _document;
    private bool _menuOpen;
    private bool _renderPending;
    public int ContentWidth { get; private set; }
    private int _offset;

    public void Nudge(int delta)
    {
        var max = Math.Max(0, ContentWidth - Math.Max(40, Width));
        var next = Math.Clamp(_offset + delta, 0, max);
        var shift = _offset - next;
        _offset = next;
        if (shift == 0) return;
        foreach (Control child in Controls)
            child.Left += shift;
    }

    public SpaceStrip()
    {
        Height = 34;
        AllowDrop = true;
        AutoScroll = false;
    }

    public void Render(TabzDocument document, Palette theme)
    {
        _document = document;
        _theme = theme;
        if (_menuOpen)
        {
            _renderPending = true;
            return;
        }
        Rebuild();
    }

    private void Rebuild()
    {
        var document = _document;
        var theme = _theme;
        if (document == null || theme == null) return;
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
            chip.Click += (_, _) => { if (!chip.IsDisposed) SpaceSelected?.Invoke(id); };
            chip.MenuRequested += (sender, point) =>
            {
                if (sender.IsDisposed || !sender.IsHandleCreated) return;
                var screen = sender.PointToScreen(point);
                var spaceId = id;
                _menuOpen = true;
                BeginInvoke(() =>
                {
                    if (IsDisposed || _theme == null || _document == null) { _menuOpen = false; return; }
                    var current = _document.Spaces.FirstOrDefault(s => s.Id == spaceId);
                    if (current == null) { _menuOpen = false; FinishMenu(); return; }
                    var menu = Menus.BuildSpace(current, _theme, () => RenameSpace?.Invoke(spaceId), current.IsMain ? null : () => DeleteSpace?.Invoke(spaceId), () => AddSubgroup?.Invoke());
                    menu.Closed += (_, _) => BeginInvoke(new Action(FinishMenu));
                    menu.Show(this, PointToClient(screen));
                });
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
        ContentWidth = plus.Right + 8;
        _ = index;
    }

    private void FinishMenu()
    {
        _menuOpen = false;
        if (!_renderPending) return;
        _renderPending = false;
        Rebuild();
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
    private readonly QuietButton _scrollLeft = new() { Icon = IconKind.ChevronLeft, Width = 22, Height = 30, Flat = true, Visible = false };
    private readonly QuietButton _scrollRight = new() { Icon = IconKind.ChevronRight, Width = 22, Height = 30, Flat = true, Visible = false };
    private readonly SpaceStrip _spaces = new();
    private readonly Panel _search = new() { Height = 32 };
    private readonly TextBox _query = new() { BorderStyle = BorderStyle.None };
    private readonly QuietButton _clear = new() { Label = "×", Width = 22, Height = 22, Flat = true };
    private readonly QuietButton _view = new() { Icon = IconKind.Arrow, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _edit = new() { Icon = IconKind.Pencil, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _reorder = new() { Icon = IconKind.Move, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _bulk = new() { Icon = IconKind.Check, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _lock = new() { Icon = IconKind.Unlock, Width = 32, Height = 32, Flat = true, Soft = true };
    private readonly QuietButton _themeButton = new() { Icon = IconKind.Sun, Width = 32, Height = 32, Flat = true };
    private readonly QuietButton _style = new() { Icon = IconKind.Sliders, Width = 32, Height = 32, Flat = true };
    private readonly Label _hint = new() { Text = "Ctrl+K", AutoSize = false, TextAlign = ContentAlignment.MiddleRight };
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
        _search.Controls.Add(_hint);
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
            _hint.Visible = _query.TextLength == 0;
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
        _spaces.AddSubgroup += () => AddSubgroup?.Invoke();
        _spaces.ReorderSpace += (id, index) => ReorderSpace?.Invoke(id, index);
        _spaces.MoveGroupToSpace += (group, space) => MoveGroupToSpace?.Invoke(group, space);
        _tips.SetToolTip(_sidebar, "Sidebar — switch between the board and the sidebar");
        _tips.SetToolTip(_collapse, "Collapse or expand all groups");
        _tips.SetToolTip(_scrollLeft, "Scroll spaces left");
        _tips.SetToolTip(_scrollRight, "Scroll spaces right");
        _tips.SetToolTip(_view, "View mode — click bookmarks to open");
        _tips.SetToolTip(_edit, "Edit mode — click any bookmark or group to edit");
        _tips.SetToolTip(_reorder, "Reorder mode — drag groups or bookmarks to rearrange");
        _tips.SetToolTip(_bulk, "Bulk select — select multiple bookmarks to highlight, move, or delete");
        _tips.SetToolTip(_lock, "Lock current mode (stay in mode after each action)");
        _tips.SetToolTip(_themeButton, "Theme — cycle system, light, and dark");
        _tips.SetToolTip(_style, "Styling and settings");
        _tips.SetToolTip(_data, "Import and backup");
        _tips.SetToolTip(_create, "Add new");
        _tips.SetToolTip(_clear, "Clear search");
    }

    public event Action<string>? SpaceSelected;
    public event Action? AddSpace;
    public event Action<string>? RenameSpace;
    public event Action<string>? DeleteSpace;
    public event Action? AddSubgroup;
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

    public void FocusSearch() => FocusSafe.SelectAll(_query);

    public void ClearSearch()
    {
        _quiet = true;
        _query.Clear();
        _quiet = false;
        _clear.Visible = false;
        _hint.Visible = true;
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
        _sidebar.Art = "sidebar";
        _collapse.Art = collapsed ? "expand_all" : "collapse_all";
        _view.Art = "view";
        _edit.Art = "edit";
        _reorder.Art = "reorder";
        _bulk.Art = "select";
        _lock.Art = session.Locked ? "lock_closed" : "lock_open";
        _style.Art = "styling";
        _themeButton.Art = "theme";
        _data.Art = "import";
        _create.Art = "add";
        _collapse.Icon = collapsed ? IconKind.ChevronDown : IconKind.ChevronUp;
        _view.Active = session.Mode == WorkMode.View;
        _edit.Active = session.Mode == WorkMode.Edit;
        _reorder.Active = session.Mode == WorkMode.Reorder;
        _bulk.Active = session.Mode == WorkMode.Bulk;
        _lock.Icon = session.Locked ? IconKind.Lock : IconKind.Unlock;
        _lock.Active = session.Locked;
        foreach (var button in new[] { _view, _edit, _reorder, _bulk, _lock })
        {
            button.Bare = true;
            button.IconOpacity = button.Active ? 1f : ModeChrome.InactiveOpacity;
        }
        _themeButton.Icon = IconKind.Sun;
        _style.Icon = IconKind.Sliders;
        _search.BackColor = theme.Input;
        _query.BackColor = theme.Input;
        _query.ForeColor = theme.Ink;
        _query.Font = theme.Ui;
        _hint.Font = theme.Small;
        _hint.ForeColor = theme.Faint;
        _hint.BackColor = theme.Input;
        Native.Cue(_query, "Search bookmarks...");
        _quiet = true;
        if (_query.Text != query) _query.Text = query;
        _quiet = false;
        _clear.Visible = _query.TextLength > 0;
        _hint.Visible = _query.TextLength == 0;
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
        _spaces.Nudge(delta);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        var y = 16;
        var right = Width - 16;
        _create.SetBounds(right - 36, y - 2, 36, 36);
        _data.SetBounds(_create.Left - 40, y, 32, 32);
        _themeButton.SetBounds(_data.Left - 36, y, 32, 32);
        _style.SetBounds(_themeButton.Left - 36, y, 32, 32);
        _lock.SetBounds(_style.Left - 40, y, 32, 32);
        _bulk.SetBounds(_lock.Left - 34, y, 32, 32);
        _reorder.SetBounds(_bulk.Left - 34, y, 32, 32);
        _edit.SetBounds(_reorder.Left - 34, y, 32, 32);
        _view.SetBounds(_edit.Left - 34, y, 32, 32);
        var hintWidth = TextRenderer.MeasureText("Ctrl+K", _hint.Font ?? Font).Width + 8;
        var searchWidth = SearchChrome.BoxWidth(hintWidth, 16, 10);
        _search.SetBounds(_view.Left - searchWidth - 12, y, searchWidth, 32);
        _clear.SetBounds(_search.Width - 26, 5, 22, 22);
        _hint.SetBounds(_search.Width - hintWidth - 28, 6, hintWidth, 20);
        _query.SetBounds(28, 8, Math.Max(40, _hint.Left - 32), 18);
        _sidebar.SetBounds(100, y, 32, 32);
        _collapse.SetBounds(136, y, 32, 32);
        var spaceLeft = 176;
        var spaceRight = _search.Left - 8;
        _arrows = _spaces.ContentWidth > Math.Max(80, spaceRight - spaceLeft);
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
        TextRenderer.DrawText(g, "Tabz", theme.Strong, new Rectangle(52, 0, 56, Height), theme.Ink, Ui.TextFlags);
        var search = _search.Bounds;
        using var box = Geo.Round(new RectangleF(search.X, search.Y, search.Width, search.Height), 16);
        using var border = new Pen(theme.Line);
        g.DrawPath(border, box);
        var searchArt = ToolbarArt.Get("search", theme.Dark);
        if (searchArt != null)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(searchArt, new Rectangle(search.X + 8, search.Y + 8, 16, 16));
        }
        var modes = Rectangle.Union(_view.Bounds, _lock.Bounds);
        modes.Inflate(6, 6);
        using (var tray = Geo.Round(modes, modes.Height / 2f))
        using (var fill = new SolidBrush(theme.Dark ? Color.FromArgb(42, 45, 52) : Color.FromArgb(237, 239, 242)))
        using (var edge = new Pen(theme.Dark ? Color.FromArgb(56, 60, 70) : Color.FromArgb(224, 227, 232)))
        {
            g.FillPath(fill, tray);
            g.DrawPath(edge, tray);
        }
        foreach (var button in new[] { _view, _edit, _reorder, _bulk, _lock })
        {
            if (!button.Active) continue;
            var raised = button.Bounds;
            raised.Inflate(-2, -3);
            var shadow = raised;
            shadow.Offset(0, 1);
            using var shade = Geo.Round(shadow, shadow.Height / 2f);
            using var shadeBrush = new SolidBrush(theme.Dark ? Color.FromArgb(40, 0, 0, 0) : Color.FromArgb(28, 90, 98, 110));
            g.FillPath(shadeBrush, shade);
            using var face = Geo.Round(raised, raised.Height / 2f);
            using var faceBrush = new SolidBrush(theme.Dark ? Color.FromArgb(62, 67, 79) : Color.White);
            using var facePen = new Pen(theme.Dark ? Color.FromArgb(122, 132, 150) : Color.FromArgb(168, 175, 186), 1.5f);
            g.FillPath(faceBrush, face);
            g.DrawPath(facePen, face);
        }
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
    public event Action? Dismissed;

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
        else Dismissed?.Invoke();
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
