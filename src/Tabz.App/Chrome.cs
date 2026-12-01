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
            && (Math.Abs(e.X - start.X) > 4 || Math.Abs(e.Y - start.Y) > 4))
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
    private readonly SpaceStrip _spaces = new();
    private readonly QuietButton _fold = new() { Height = 32, Flat = true };
    private readonly QuietButton _select = new() { Height = 32, Flat = true };
    private readonly QuietButton _board = new() { Icon = IconKind.Board, Width = 32, Height = 32, Flat = true };
    private readonly QuietButton _sidebar = new() { Icon = IconKind.Sidebar, Width = 32, Height = 32, Flat = true };
    private readonly QuietButton _search = new() { Icon = IconKind.Search, Width = 32, Height = 32, Flat = true };
    private readonly QuietButton _settings = new() { Icon = IconKind.Settings, Width = 32, Height = 32, Flat = true };
    private readonly ToolTip _tips = new() { InitialDelay = 400 };
    private Palette? _theme;
    private string _count = "";
    private int _countX;

    public TopBar()
    {
        Height = 60;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Controls.AddRange(new Control[] { _spaces, _fold, _select, _board, _sidebar, _search, _settings });
        _fold.Click += (_, _) => ToggleFold?.Invoke();
        _select.Click += (_, _) => ToggleBulk?.Invoke();
        _board.Click += (_, _) => ShowBoard?.Invoke();
        _sidebar.Click += (_, _) => ShowSidebar?.Invoke();
        _search.Click += (_, _) => Search?.Invoke();
        _settings.Click += (_, _) => Settings?.Invoke();
        _spaces.SpaceSelected += id => SpaceSelected?.Invoke(id);
        _spaces.AddSpace += () => AddSpace?.Invoke();
        _spaces.RenameSpace += id => RenameSpace?.Invoke(id);
        _spaces.DeleteSpace += id => DeleteSpace?.Invoke(id);
        _spaces.ReorderSpace += (id, index) => ReorderSpace?.Invoke(id, index);
        _spaces.MoveGroupToSpace += (group, space) => MoveGroupToSpace?.Invoke(group, space);
        _tips.SetToolTip(_board, "Board layout");
        _tips.SetToolTip(_sidebar, "Sidebar layout");
        _tips.SetToolTip(_search, "Search  Ctrl+K");
        _tips.SetToolTip(_settings, "Settings");
        _tips.SetToolTip(_fold, "Fold or unfold this space");
        _tips.SetToolTip(_select, "Select bookmarks and groups");
    }

    public event Action<string>? SpaceSelected;
    public event Action? AddSpace;
    public event Action<string>? RenameSpace;
    public event Action<string>? DeleteSpace;
    public event Action<string, int>? ReorderSpace;
    public event Action<string, string>? MoveGroupToSpace;
    public event Action? ToggleFold;
    public event Action? ToggleBulk;
    public event Action? ShowBoard;
    public event Action? ShowSidebar;
    public event Action? Search;
    public event Action? Settings;

    public void Render(Library library, Palette theme, bool bulk)
    {
        _theme = theme;
        BackColor = theme.Page;
        var space = library.Document.Spaces.FirstOrDefault(s => s.Id == library.Document.ActiveSpaceId);
        var count = 0;
        if (space != null)
        {
            foreach (var group in space.Groups)
                count += group.Bookmarks.Count + group.Subgroups.Sum(s => s.Bookmarks.Count);
        }
        _count = count == 1 ? "1 link" : count + " links";
        _fold.Theme = theme;
        _fold.Label = space?.Folded == true ? "Unfold" : "Fold";
        _fold.Width = 78;
        _select.Theme = theme;
        _select.Active = bulk;
        _select.Label = bulk ? "Done" : "Select";
        _select.Width = 78;
        _board.Theme = theme;
        _board.Active = library.Document.Settings.Layout == DesktopLayout.Main;
        _sidebar.Theme = theme;
        _sidebar.Active = library.Document.Settings.Layout == DesktopLayout.Sidebar;
        _search.Theme = theme;
        _settings.Theme = theme;
        _spaces.Render(library.Document, theme);
        PerformLayout();
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        var y = 14;
        var right = Width - 16;
        _settings.SetBounds(right - 32, y, 32, 32);
        _search.SetBounds(_settings.Left - 36, y, 32, 32);
        _sidebar.SetBounds(_search.Left - 36, y, 32, 32);
        _board.SetBounds(_sidebar.Left - 36, y, 32, 32);
        _select.SetBounds(_board.Left - 86, y, 78, 32);
        _fold.SetBounds(_select.Left - 84, y, 78, 32);
        _countX = _fold.Left - 78;
        _spaces.SetBounds(92, 13, Math.Max(40, _countX - 100), 34);
        base.OnLayout(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = _theme;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(theme?.Page ?? Color.White);
        if (theme == null) return;
        using var mark = Geo.Round(new RectangleF(16, 18, 24, 24), 7);
        using var black = new SolidBrush(theme.Dark ? theme.Chip : Color.FromArgb(17, 17, 17));
        using var paper = new SolidBrush(theme.Dark ? theme.ChipText : Color.White);
        g.FillPath(black, mark);
        g.FillPolygon(paper, new[]
        {
            new PointF(23, 23), new PointF(33, 23), new PointF(33, 37), new PointF(28, 33.5f), new PointF(23, 37)
        });
        TextRenderer.DrawText(g, "tabz", theme.Strong, new Rectangle(46, 0, 50, Height), theme.Ink, Ui.TextFlags);
        if (_countX > 150)
            TextRenderer.DrawText(g, _count, theme.Small, new Rectangle(_countX, 0, 72, Height), theme.Faint, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        using var line = new Pen(theme.Line);
        g.DrawLine(line, 0, Height - 1, Width, Height - 1);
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
