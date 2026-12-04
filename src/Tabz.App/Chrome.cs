namespace Tabz.App;

internal sealed class SpaceStrip : Control
{
    public event Action<string>? SpaceSelected;
    public event Action? AddSpace;
    public event Action<string>? RenameSpace;
    public event Action<string>? DeleteSpace;
    public event Action? AddSubgroup;
    public event Action<string, int>? ReorderSpace;
    public event Action<string, string>? MoveGroupToSpace;

    private readonly QuietButton _plus = new() { Icon = IconKind.Plus, Flat = true, Width = 30, Height = 30 };
    private Palette? _theme;
    private TabzDocument? _document;
    private SpaceBarPlan? _plan;
    private string? _dropId;
    private bool _menuOpen;
    private bool _renderPending;
    private Point? _down;
    private string? _press;
    private bool _dragged;
    public int ContentWidth { get; private set; }
    private int _offset;

    public SpaceStrip()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Height = 40;
        AllowDrop = true;
        Controls.Add(_plus);
        _plus.Click += (_, _) => AddSpace?.Invoke();
    }

    public void Nudge(int delta)
    {
        var max = Math.Max(0, ContentWidth - Math.Max(40, Width));
        var next = Math.Clamp(_offset + delta, 0, max);
        if (next == _offset) return;
        _offset = next;
        PlacePlus();
        Invalidate();
    }

    public void SetDropHighlight(string? id)
    {
        if (_dropId == id) return;
        _dropId = id;
        Rebuild();
    }

    public string? HitScreen(Point screen)
    {
        if (IsDisposed || !IsHandleCreated || !Visible) return null;
        var local = PointToClient(screen);
        if (local.X < 0 || local.Y < 0 || local.X >= Width || local.Y >= Height) return null;
        return HitContent(local.X + _offset, local.Y);
    }

    public void Render(TabzDocument document, Palette theme)
    {
        _document = document;
        _theme = theme;
        _plus.Theme = theme;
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
        var specs = document.Spaces.Select(space => (space.Id, Ui.Measure(space.Name, theme.Ui), space.Id == document.ActiveSpaceId)).ToList();
        _plan = SpaceBarLayout.Compose(specs, theme.Dark, _dropId);
        ContentWidth = _plan.ContentWidth;
        PlacePlus();
        Invalidate();
    }

    private void PlacePlus()
    {
        if (_plan == null) return;
        _plus.SetBounds(_plan.Plus.X - _offset, _plan.Plus.Y, _plan.Plus.Width, _plan.Plus.Height);
    }

    private string? HitContent(int x, int y) => _plan == null ? null : SpaceBarLayout.Hit(_plan, x, y);

    private void FinishMenu()
    {
        _menuOpen = false;
        if (!_renderPending) return;
        _renderPending = false;
        Rebuild();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (IsDisposed) return;
        if (e.Button == MouseButtons.Left)
        {
            _down = e.Location;
            _press = HitContent(e.X + _offset, e.Y);
            _dragged = false;
            Capture = true;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_down is Point start && e.Button == MouseButtons.Left && !_dragged && _press != null
            && DragMetrics.Passed(e.X - start.X, e.Y - start.Y))
            _dragged = true;
        var id = HitContent(e.X + _offset, e.Y);
        if (id != _dropId && _dragged)
            SetDropHighlight(id);
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (IsDisposed) return;
        Capture = false;
        if (e.Button == MouseButtons.Right)
        {
            var id = HitContent(e.X + _offset, e.Y);
            if (id != null) ShowMenu(id, PointToScreen(e.Location));
            return;
        }
        if (e.Button == MouseButtons.Left && _dragged && _press != null && _plan != null)
        {
            var index = _plan.Chips.Count;
            var x = e.X + _offset;
            for (var i = 0; i < _plan.Chips.Count; i++)
            {
                var chip = _plan.Chips[i].Bounds;
                if (x < chip.Right)
                {
                    index = i + (x > chip.Left + chip.Width / 2 ? 1 : 0);
                    break;
                }
            }
            var moving = _press;
            _dragged = false;
            _press = null;
            SetDropHighlight(null);
            ReorderSpace?.Invoke(moving, index);
            return;
        }
        if (e.Button == MouseButtons.Left && !_dragged)
        {
            var id = _press ?? HitContent(e.X + _offset, e.Y);
            if (id != null) SpaceSelected?.Invoke(id);
        }
        _dragged = false;
        _press = null;
        SetDropHighlight(null);
        base.OnMouseUp(e);
    }

    private void ShowMenu(string spaceId, Point screen)
    {
        if (IsDisposed || !IsHandleCreated) return;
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
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = _theme;
        var plan = _plan;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(theme?.Page ?? Parent?.BackColor ?? SystemColors.Control);
        if (theme == null || plan == null || _document == null) return;
        var shift = _offset;
        var tray = new Rectangle(plan.Tray.X - shift, plan.Tray.Y, plan.Tray.Width, plan.Tray.Height);
        PillTray.PaintTray(g, tray, theme.Dark);
        foreach (var chip in plan.Chips)
        {
            var bounds = new Rectangle(chip.Bounds.X - shift, chip.Bounds.Y, chip.Bounds.Width, chip.Bounds.Height);
            if (chip.Active)
                PillTray.PaintRaised(g, bounds, theme.Dark);
            if (chip.DropTarget)
            {
                using var glow = new SolidBrush(Color.FromArgb(36, 37, 99, 235));
                using var ring = new Pen(Color.FromArgb(37, 99, 235), 2f);
                using var path = Geo.Round(bounds, bounds.Height / 2f);
                g.FillPath(glow, path);
                g.DrawPath(ring, path);
            }
            var space = _document.Spaces.FirstOrDefault(s => s.Id == chip.Id);
            var ink = chip.Active ? theme.Ink : theme.Muted;
            TextRenderer.DrawText(g, space?.Name ?? "", theme.Ui, bounds, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        if (Payload.TryRead(e, out var payload) && payload.Kind is "space" or "group")
        {
            e.Effect = DragDropEffects.Move;
            var local = PointToClient(new Point(e.X, e.Y));
            SetDropHighlight(HitContent(local.X + _offset, local.Y));
        }
        else
        {
            e.Effect = DragDropEffects.None;
            SetDropHighlight(null);
        }
        base.OnDragOver(e);
    }

    protected override void OnDragLeave(EventArgs e)
    {
        SetDropHighlight(null);
        base.OnDragLeave(e);
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        SetDropHighlight(null);
        if (!Payload.TryRead(e, out var payload) || _plan == null) return;
        var local = PointToClient(new Point(e.X, e.Y));
        var x = local.X + _offset;
        var target = HitContent(x, local.Y);
        var index = _plan.Chips.Count;
        for (var i = 0; i < _plan.Chips.Count; i++)
        {
            var chip = _plan.Chips[i].Bounds;
            if (x < chip.Right)
            {
                index = i + (x > chip.Left + chip.Width / 2 ? 1 : 0);
                break;
            }
        }
        if (payload.Kind == "space") ReorderSpace?.Invoke(payload.A, index);
        else if (payload.Kind == "group" && target != null) MoveGroupToSpace?.Invoke(payload.B, target);
        base.OnDragDrop(e);
    }
}

internal sealed class ModeStrip : Control
{
    private readonly ToolTip _tips = new() { InitialDelay = 400 };
    private Palette? _theme;
    private WorkMode _mode = WorkMode.View;
    private bool _locked;
    private bool _flow;
    private ModeTrayPlan _plan = ModeTrayLayout.Compose(false, WorkMode.View, false);

    public event Action<WorkMode>? ModePicked;
    public event Action? ToggleLock;
    public event Action? ToggleFlow;

    public ModeStrip()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Size = new Size(_plan.Tray.Width, _plan.Tray.Height);
        Cursor = Cursors.Hand;
        _tips.SetToolTip(this, "View mode — click bookmarks to open");
    }

    public void Apply(Palette theme, WorkMode mode, bool locked, bool flow)
    {
        var repaint = _theme != theme || ModeTrayLayout.NeedsRepaint(_mode, _locked, mode, locked, _flow, flow);
        _theme = theme;
        _mode = mode;
        _locked = locked;
        _flow = flow;
        _plan = ModeTrayLayout.Compose(theme.Dark, mode, locked, flow);
        Size = new Size(_plan.Tray.Width, _plan.Tray.Height);
        if (repaint) Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var id = ModeTrayLayout.Hit(_plan, e.X, e.Y);
        _tips.SetToolTip(this, id switch
        {
            "edit" => "Edit mode — click any bookmark or group to edit",
            "reorder" => "Reorder mode — drag groups or bookmarks to rearrange",
            "select" => "Bulk select — select multiple bookmarks to highlight, move, or delete",
            "flow" => "Flow",
            "lock" => "Lock current mode (stay in mode after each action)",
            "view" => "View mode — click bookmarks to open",
            _ => ""
        });
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        var id = ModeTrayLayout.Hit(_plan, e.X, e.Y);
        if (id == "lock") ToggleLock?.Invoke();
        else if (id == "flow") ToggleFlow?.Invoke();
        else if (id == "edit") ModePicked?.Invoke(WorkMode.Edit);
        else if (id == "reorder") ModePicked?.Invoke(WorkMode.Reorder);
        else if (id == "select") ModePicked?.Invoke(WorkMode.Bulk);
        else if (id == "view") ModePicked?.Invoke(WorkMode.View);
        base.OnMouseUp(e);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        var page = _theme?.Page ?? Parent?.BackColor ?? SystemColors.Control;
        g.Clear(page);
        var dark = _theme?.Dark == true;
        PillTray.PaintTray(g, new Rectangle(0, 0, _plan.Tray.Width, _plan.Tray.Height), dark);
        foreach (var pill in _plan.ActivePills)
            PillTray.PaintRaised(g, new Rectangle(pill.X, pill.Y, pill.Width, pill.Height), dark);
        foreach (var segment in _plan.Segments)
        {
            var artName = segment.Id switch
            {
                "edit" => "edit",
                "reorder" => "reorder",
                "select" => "select",
                "flow" => "flow",
                "lock" => _locked ? "lock_closed" : "lock_open",
                _ => "view"
            };
            var art = _theme == null ? null : ToolbarArt.Get(artName, dark);
            var box = new Rectangle(segment.Bounds.X + (segment.Bounds.Width - 20) / 2, segment.Bounds.Y + (segment.Bounds.Height - 20) / 2, 20, 20);
            if (art != null) PillTray.DrawIcon(g, art, box, segment.Opacity);
            else Icons.Draw(g, box, IconKind.Arrow, Color.FromArgb((int)(segment.Opacity * 255), _theme?.Ink ?? Color.Black), 1.6f);
        }
    }
}

internal static class PillTray
{
    public static void PaintTray(Graphics g, Rectangle bounds, bool dark)
    {
        if (bounds.Width < 4 || bounds.Height < 4) return;
        var rect = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
        using var path = Geo.Round(rect, rect.Height / 2f);
        using var fill = new SolidBrush(Hex(dark ? ModeChrome.DarkTray : ModeChrome.LightTray));
        using var edge = new Pen(Hex(dark ? ModeChrome.DarkTrayBorder : ModeChrome.LightTrayBorder), 1f);
        g.FillPath(fill, path);
        g.DrawPath(edge, path);
    }

    public static void PaintRaised(Graphics g, Rectangle bounds, bool dark)
    {
        if (bounds.Width < 4 || bounds.Height < 4) return;
        var shadow = bounds;
        shadow.Offset(0, 1);
        using (var shadePath = Geo.Round(shadow, shadow.Height / 2f))
        using (var shade = new SolidBrush(Color.FromArgb(ModeChrome.ShadowAlpha, 0, 0, 0)))
            g.FillPath(shade, shadePath);
        var face = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
        using var path = Geo.Round(face, face.Height / 2f);
        using var fill = new SolidBrush(Hex(dark ? ModeChrome.DarkActive : ModeChrome.LightActive));
        using var pen = new Pen(Hex(dark ? ModeChrome.DarkActiveBorder : ModeChrome.LightActiveBorder), ModeChrome.ActiveBorderWidth);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
    }

    public static void DrawIcon(Graphics g, Image art, Rectangle box, float opacity)
    {
        if (opacity >= 0.99f)
        {
            g.DrawImage(art, box);
            return;
        }
        var matrix = new ColorMatrix { Matrix33 = opacity };
        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(matrix);
        g.DrawImage(art, box, 0, 0, art.Width, art.Height, GraphicsUnit.Pixel, attributes);
    }

    private static Color Hex(string html) => ColorTranslator.FromHtml(html);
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
    private readonly ModeStrip _modes = new();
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
            _modes, _themeButton, _style, _data, _create
        });
        _sidebar.Click += (_, _) => ToggleLayout?.Invoke();
        _collapse.Click += (_, _) => ToggleFold?.Invoke();
        _scrollLeft.Click += (_, _) => NudgeSpaces(-140);
        _scrollRight.Click += (_, _) => NudgeSpaces(140);
        _modes.ModePicked += mode => ModePicked?.Invoke(mode);
        _modes.ToggleLock += () => ToggleLock?.Invoke();
        _modes.ToggleFlow += () => ToggleFlow?.Invoke();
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
    public event Action? ToggleFlow;
    public event Action<string>? QueryChanged;
    public event Action? QueryDismissed;
    public event Action? CycleTheme;
    public event Action? OpenStyle;
    public event Action? OpenData;
    public event Action? OpenCreate;

    public string? SpaceAt(Point screen) => _spaces.HitScreen(screen);

    public void HighlightSpace(string? id) => _spaces.SetDropHighlight(id);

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
        Apply(theme, _sidebar, _collapse, _scrollLeft, _scrollRight, _clear, _themeButton, _style, _data);
        _create.Theme = theme;
        _sidebar.Active = library.Document.Settings.Layout == DesktopLayout.Sidebar;
        _sidebar.Art = "sidebar";
        _collapse.Art = collapsed ? "expand_all" : "collapse_all";
        _modes.Apply(theme, session.Mode, session.Locked, space?.Flow == true);
        _style.Art = "styling";
        _themeButton.Art = "theme";
        _data.Art = "import";
        _create.Art = "add";
        _collapse.Icon = collapsed ? IconKind.ChevronDown : IconKind.ChevronUp;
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
        _modes.SetBounds(_style.Left - _modes.Width - 8, y - 6, _modes.Width, _modes.Height);
        var hintWidth = TextRenderer.MeasureText("Ctrl+K", _hint.Font ?? Font).Width + 8;
        var searchWidth = SearchChrome.BoxWidth(hintWidth, 16, 10);
        _search.SetBounds(_modes.Left - searchWidth - 12, y, searchWidth, 32);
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
            _spaces.SetBounds(_scrollLeft.Right + 4, 12, Math.Max(40, _scrollRight.Left - _scrollLeft.Right - 8), 40);
        }
        else
            _spaces.SetBounds(spaceLeft, 12, Math.Max(40, spaceRight - spaceLeft), 40);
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
