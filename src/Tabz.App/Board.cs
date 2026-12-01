namespace Tabz.App;

internal sealed class PillControl : Control
{
    private readonly IDesk _desk;
    private readonly Bookmark _bookmark;
    private bool _hover;
    private bool _copyHover;
    private Point? _down;
    private bool _dragged;
    public Image? Favicon;

    public PillControl(IDesk desk, Bookmark bookmark)
    {
        _desk = desk;
        _bookmark = bookmark;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
        Height = desk.Theme.PillHeight;
        TabStop = true;
        AccessibleName = bookmark.Title;
        AccessibleRole = AccessibleRole.PushButton;
        Favicon = desk.Appearance.Icons == IconMode.Favicons ? desk.PeekFavicon(bookmark.Url) : null;
    }

    public Bookmark Bookmark => _bookmark;

    public int PreferredWidth
    {
        get
        {
            var text = Ui.Measure(_bookmark.Title, _desk.Theme.Ui);
            var copy = ShowsCopy ? 22 : 0;
            return 8 + _desk.Theme.IconSize + 8 + text + copy + 12;
        }
    }

    private bool ShowsCopy => LaunchTargets.ShowsCopy(_bookmark, _desk.Appearance);
    private Rectangle CopyBounds => new(Width - 26, (Height - 16) / 2, 16, 16);

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _copyHover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var copy = ShowsCopy && CopyBounds.Contains(e.Location);
        if (copy != _copyHover) { _copyHover = copy; Invalidate(); }
        if (_down is Point start && e.Button == MouseButtons.Left && !_dragged)
        {
            if (Math.Abs(e.X - start.X) > 4 || Math.Abs(e.Y - start.Y) > 4)
            {
                _dragged = true;
                _down = null;
                Payload.Start(this, "bookmark", _bookmark.Id);
            }
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        _desk.Focus(_bookmark.Id);
        if (e.Button == MouseButtons.Left) { _down = e.Location; _dragged = false; }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            Menus.Bookmark(this, e.Location, _bookmark, _desk);
            return;
        }
        if (e.Button == MouseButtons.Left && !_dragged)
        {
            if (ShowsCopy && CopyBounds.Contains(e.Location)) _desk.CopyBookmark(_bookmark);
            else if (_desk.Bulk) _desk.SelectBookmark(_bookmark.Id);
            else _desk.Activate(_bookmark);
        }
        _dragged = false;
        _down = null;
        base.OnMouseUp(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter) { _desk.Activate(_bookmark); e.Handled = true; }
        else if (e.KeyCode == Keys.Space && _desk.Bulk) { _desk.SelectBookmark(_bookmark.Id); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = _desk.Theme;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? theme.Page);
        var highlight = LaunchTargets.EffectiveHighlight(_bookmark, _desk.Appearance);
        var (back, border) = string.IsNullOrEmpty(highlight) ? (theme.Pill, theme.PillBorder) : theme.Tint(highlight);
        if (_hover && string.IsNullOrEmpty(highlight)) back = theme.PillHover;
        var selected = _desk.IsBookmarkSelected(_bookmark.Id);
        if (selected) border = theme.Ink;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Geo.Round(rect, theme.Radius);
        using var fill = new SolidBrush(back);
        using var pen = new Pen(border, selected ? 1.6f : 1f);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
        var icon = theme.IconSize;
        var iconRect = new Rectangle(8, (Height - icon) / 2, icon, icon);
        if (Favicon != null && _desk.Appearance.Icons == IconMode.Favicons)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(Favicon, iconRect);
        }
        else Icons.Draw(g, iconRect, Icons.For(_bookmark), theme.Muted, 1.2f);
        var right = Width - 10;
        if (ShowsCopy)
        {
            Icons.Draw(g, CopyBounds, IconKind.Copy, _copyHover ? theme.Ink : theme.Faint, 1.15f);
            right = CopyBounds.Left - 4;
        }
        TextRenderer.DrawText(g, _bookmark.Title, theme.Ui, new Rectangle(iconRect.Right + 8, 0, Math.Max(8, right - iconRect.Right - 8), Height), theme.Ink, Ui.TextFlags);
    }
}

internal sealed class LinkStack : Panel
{
    private readonly IDesk _desk;
    private readonly string _groupId;
    private readonly string? _subgroupId;
    private readonly List<PillControl> _pills = new();
    private int _marker = -1;

    public LinkStack(IDesk desk, string groupId, string? subgroupId)
    {
        _desk = desk;
        _groupId = groupId;
        _subgroupId = subgroupId;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        AllowDrop = true;
        BackColor = desk.Theme.Surface == GroupSurfaceStyle.Separated ? desk.Theme.Card : desk.Theme.Page;
    }

    public int Count => _pills.Count;

    public void Add(PillControl pill)
    {
        _pills.Add(pill);
        Controls.Add(pill);
    }

    public int Arrange(int width)
    {
        var y = 0;
        var gap = 6;
        foreach (var pill in _pills)
        {
            var w = Math.Min(Math.Max(72, pill.PreferredWidth), Math.Max(72, width));
            pill.SetBounds(0, y, w, _desk.Theme.PillHeight);
            y += _desk.Theme.PillHeight + gap;
        }
        Height = Math.Max(0, y - (y == 0 ? 0 : gap));
        return Height;
    }

    private int IndexAt(int y)
    {
        for (var i = 0; i < _pills.Count; i++)
        {
            var mid = _pills[i].Top + _pills[i].Height / 2;
            if (y < mid) return i;
        }
        return _pills.Count;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        if (Payload.TryRead(e, out var payload) && payload.Kind == "bookmark")
        {
            e.Effect = DragDropEffects.Move;
            var local = PointToClient(new Point(e.X, e.Y));
            var marker = IndexAt(local.Y);
            if (marker != _marker) { _marker = marker; Invalidate(); }
        }
        else e.Effect = DragDropEffects.None;
        base.OnDragOver(e);
    }

    protected override void OnDragLeave(EventArgs e)
    {
        _marker = -1;
        Invalidate();
        base.OnDragLeave(e);
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        if (Payload.TryRead(e, out var payload) && payload.Kind == "bookmark")
        {
            var index = _marker < 0 ? _pills.Count : _marker;
            _desk.DropBookmark(payload.A, _groupId, _subgroupId, index);
        }
        _marker = -1;
        base.OnDragDrop(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        if (_marker < 0) return;
        var y = _marker >= _pills.Count ? Height - 1 : _pills[_marker].Top - 3;
        using var pen = new Pen(_desk.Theme.Ink, 2f);
        e.Graphics.DrawLine(pen, 0, y, Math.Max(24, Width / 2), y);
    }
}

internal sealed class GroupHeader : Control
{
    private readonly IDesk _desk;
    private readonly Group _group;
    private readonly string _spaceId;
    private readonly int _index;
    private bool _hover;
    private Point? _down;
    private bool _dragged;

    public GroupHeader(IDesk desk, Group group, string spaceId, int index)
    {
        _desk = desk;
        _group = group;
        _spaceId = spaceId;
        _index = index;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        Height = 30;
        Cursor = Cursors.Hand;
        AllowDrop = true;
        TabStop = true;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        _desk.Focus(_group.Id);
        if (e.Button == MouseButtons.Left) { _down = e.Location; _dragged = false; }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_down is Point start && e.Button == MouseButtons.Left && !_dragged && (Math.Abs(e.X - start.X) > 4 || Math.Abs(e.Y - start.Y) > 4))
        {
            _dragged = true;
            _down = null;
            Payload.Start(this, "group", _spaceId, _group.Id);
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { Menus.Group(this, e.Location, _group, _desk); return; }
        if (e.Button == MouseButtons.Left && !_dragged)
        {
            if (e.X < 22 || !_desk.Bulk) _desk.ToggleGroup(_group.Id);
            else _desk.SelectGroup(_group.Id);
        }
        _dragged = false;
        base.OnMouseUp(e);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) _desk.RenameGroup(_group.Id);
        base.OnMouseDoubleClick(e);
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        if (!Payload.TryRead(e, out var payload)) { e.Effect = DragDropEffects.None; return; }
        e.Effect = payload.Kind is "bookmark" or "group" ? DragDropEffects.Move : DragDropEffects.None;
        base.OnDragOver(e);
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        if (!Payload.TryRead(e, out var payload)) return;
        if (payload.Kind == "bookmark") _desk.DropBookmark(payload.A, _group.Id, null, int.MaxValue);
        else if (payload.Kind == "group" && payload.A == _spaceId && payload.B != _group.Id)
        {
            var local = PointToClient(new Point(e.X, e.Y));
            var index = _index + (local.X > Width / 2 || local.Y > Height / 2 ? 1 : 0);
            _desk.DropGroup(payload.B, index);
        }
        base.OnDragDrop(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = _desk.Theme;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? theme.Page);
        var collapsed = _group.Collapsed && !_desk.Bulk;
        Icons.Draw(g, new Rectangle(2, 7, 14, 14), collapsed ? IconKind.ChevronRight : IconKind.ChevronDown, _hover ? theme.Muted : theme.Faint, 1.3f);
        var font = theme.Strong;
        var text = _group.Name;
        var width = Ui.Measure(text, font);
        var selected = _desk.IsGroupSelected(_group.Id);
        if (selected)
        {
            using var chip = Geo.Round(new RectangleF(20, 3, width + 16, Height - 6), 8);
            using var brush = new SolidBrush(theme.Hover);
            g.FillPath(brush, chip);
        }
        TextRenderer.DrawText(g, text, font, new Rectangle(28, 0, Math.Max(10, Width - 32), Height), theme.Ink, Ui.TextFlags);
        if (theme.TitleStyle == GroupTitleStyle.Underlined)
        {
            using var pen = new Pen(theme.Line);
            var underline = Math.Min(Width - 28, width + 2);
            g.DrawLine(pen, 28, Height - 4, 28 + underline, Height - 4);
        }
    }
}

internal sealed class SubgroupHeader : Control
{
    private readonly IDesk _desk;
    private readonly Subgroup _subgroup;
    private readonly string _groupId;
    private readonly int _index;
    private bool _hover;
    private Point? _down;
    private bool _dragged;

    public SubgroupHeader(IDesk desk, Subgroup subgroup, string groupId, int index)
    {
        _desk = desk;
        _subgroup = subgroup;
        _groupId = groupId;
        _index = index;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        Height = 24;
        Cursor = Cursors.Hand;
        AllowDrop = true;
        TabStop = true;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        _desk.Focus(_subgroup.Id);
        if (e.Button == MouseButtons.Left) { _down = e.Location; _dragged = false; }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_down is Point start && e.Button == MouseButtons.Left && !_dragged && (Math.Abs(e.X - start.X) > 4 || Math.Abs(e.Y - start.Y) > 4))
        {
            _dragged = true;
            _down = null;
            Payload.Start(this, "subgroup", _groupId, _subgroup.Id);
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) Menus.Subgroup(this, e.Location, _subgroup, _groupId, _desk);
        else if (e.Button == MouseButtons.Left && !_dragged) _desk.ToggleSubgroup(_subgroup.Id);
        _dragged = false;
        base.OnMouseUp(e);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) _desk.RenameSubgroup(_subgroup.Id);
        base.OnMouseDoubleClick(e);
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        if (!Payload.TryRead(e, out var payload)) { e.Effect = DragDropEffects.None; return; }
        var ok = payload.Kind == "bookmark" || (payload.Kind == "subgroup" && payload.A == _groupId && payload.B != _subgroup.Id);
        e.Effect = ok ? DragDropEffects.Move : DragDropEffects.None;
        base.OnDragOver(e);
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        if (!Payload.TryRead(e, out var payload)) return;
        if (payload.Kind == "bookmark") _desk.DropBookmark(payload.A, _groupId, _subgroup.Id, int.MaxValue);
        else if (payload.Kind == "subgroup" && payload.A == _groupId)
        {
            var local = PointToClient(new Point(e.X, e.Y));
            _desk.DropSubgroup(payload.B, _index + (local.Y > Height / 2 ? 1 : 0));
        }
        base.OnDragDrop(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = _desk.Theme;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? theme.Page);
        using var dot = new SolidBrush(theme.Dot(_subgroup.DotColor));
        g.FillEllipse(dot, 4, (Height - 7) / 2f, 7, 7);
        var color = _hover ? theme.Ink : theme.Muted;
        TextRenderer.DrawText(g, _subgroup.Name, theme.Small, new Rectangle(16, 0, Math.Max(10, Width - 32), Height), color, Ui.TextFlags);
        if (_subgroup.Collapsed && !_desk.Bulk)
            Icons.Draw(g, new Rectangle(Width - 16, 4, 14, 14), IconKind.ChevronRight, theme.Faint, 1.2f);
    }
}

internal sealed class AddRow : Control
{
    private readonly IDesk _desk;
    private readonly string _groupId;
    private bool _hover;

    public AddRow(IDesk desk, string groupId)
    {
        _desk = desk;
        _groupId = groupId;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Height = 26;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) _desk.AddBookmark(_groupId, null);
        else if (e.Button == MouseButtons.Right)
        {
            var menu = CalmMenu.Create(_desk.Theme);
            menu.Items.Add(CalmMenu.Item("Bookmark", () => _desk.AddBookmark(_groupId, null)));
            menu.Items.Add(CalmMenu.Item("Subgroup", () => _desk.AddSubgroup(_groupId)));
            menu.Show(this, e.Location);
        }
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = _desk.Theme;
        e.Graphics.Clear(Parent?.BackColor ?? theme.Page);
        TextRenderer.DrawText(e.Graphics, "+  Add New", theme.Ui, new Rectangle(2, 0, Width - 4, Height), _hover ? theme.Muted : theme.Faint, Ui.TextFlags);
    }
}

internal sealed class GroupColumn : Panel
{
    private readonly GroupHeader _header;
    private readonly LinkStack? _direct;
    private readonly List<(SubgroupHeader Header, LinkStack? Links)> _subs = new();
    private readonly AddRow _add;
    private readonly IDesk _desk;
    private readonly bool _expanded;

    public GroupColumn(IDesk desk, Group group, string spaceId, int index, bool spaceFolded)
    {
        _desk = desk;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = desk.Theme.Surface == GroupSurfaceStyle.Separated ? desk.Theme.Card : desk.Theme.Page;
        _expanded = desk.Bulk || (!spaceFolded && !group.Collapsed);
        _header = new GroupHeader(desk, group, spaceId, index);
        Controls.Add(_header);
        if (group.Bookmarks.Count > 0)
        {
            _direct = new LinkStack(desk, group.Id, null);
            foreach (var bookmark in group.Bookmarks)
                _direct.Add(MakePill(bookmark));
            Controls.Add(_direct);
        }
        for (var i = 0; i < group.Subgroups.Count; i++)
        {
            var subgroup = group.Subgroups[i];
            var header = new SubgroupHeader(desk, subgroup, group.Id, i);
            LinkStack? links = null;
            var open = desk.Bulk || !subgroup.Collapsed;
            if (open)
            {
                links = new LinkStack(desk, group.Id, subgroup.Id);
                foreach (var bookmark in subgroup.Bookmarks)
                    links.Add(MakePill(bookmark));
            }
            _subs.Add((header, links));
            Controls.Add(header);
            if (links != null) Controls.Add(links);
        }
        _add = new AddRow(desk, group.Id);
        Controls.Add(_add);
        AllowDrop = true;
    }

    private PillControl MakePill(Bookmark bookmark)
    {
        var pill = new PillControl(_desk, bookmark);
        if (_desk.Appearance.Icons == IconMode.Favicons && bookmark.Kind == BookmarkKind.Web)
        {
            _desk.WantFavicon(bookmark.Url, pill, image =>
            {
                if (image == null || pill.IsDisposed) return;
                pill.Favicon = image;
                pill.Invalidate();
            });
        }
        return pill;
    }

    public string TipFor(Bookmark bookmark) => bookmark.Kind switch
    {
        BookmarkKind.Email => bookmark.EmailTo,
        BookmarkKind.Web => bookmark.Url,
        _ => bookmark.Path
    };

    public IEnumerable<PillControl> Pills => Controls.OfType<LinkStack>().SelectMany(s => s.Controls.OfType<PillControl>());

    public int Arrange(int width)
    {
        var inner = Math.Max(80, width - 4);
        var y = 2;
        _header.SetBounds(0, y, width, 30);
        y += 34;
        if (!_expanded)
        {
            foreach (Control child in Controls)
                if (child != _header) child.Visible = false;
            Height = y;
            return Height;
        }
        if (_direct != null)
        {
            _direct.Visible = true;
            var h = _direct.Arrange(inner);
            _direct.SetBounds(2, y, inner, h);
            y += h + 10;
        }
        foreach (var (header, links) in _subs)
        {
            header.Visible = true;
            header.SetBounds(2, y, inner, 24);
            y += 26;
            if (links != null)
            {
                links.Visible = true;
                var h = links.Arrange(inner);
                links.SetBounds(2, y, inner, h);
                y += h + 8;
            }
        }
        _add.Visible = true;
        _add.SetBounds(2, y, inner, 26);
        y += 32;
        Height = y;
        return Height;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = _desk.Theme;
        var g = e.Graphics;
        Palette.PaintBackdrop(g, ClientRectangle, theme);
        if (theme.Surface != GroupSurfaceStyle.Separated) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(1, 1, Width - 3, Height - 3);
        using var path = Geo.Round(rect, theme.Radius + 4);
        using var fill = new SolidBrush(theme.Card);
        using var pen = new Pen(theme.CardBorder);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
    }
}

internal sealed class NewGroupTile : Control
{
    private readonly IDesk _desk;
    private bool _hover;
    public NewGroupTile(IDesk desk)
    {
        _desk = desk;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
        Height = 64;
    }

    public int Arrange(int width) { Height = 64; return 64; }
    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseUp(MouseEventArgs e) { if (e.Button == MouseButtons.Left) _desk.NewGroup(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = _desk.Theme;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? theme.Page);
        var rect = new RectangleF(0.5f, 8.5f, Width - 1f, 46);
        using var path = Geo.Round(rect, theme.Radius);
        using var pen = new Pen(_hover ? theme.Muted : theme.Line);
        g.DrawPath(pen, path);
        TextRenderer.DrawText(g, "+  New group", theme.Ui, Rectangle.Round(rect), _hover ? theme.Ink : theme.Faint, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

internal sealed class BoardView : Panel
{
    private readonly Panel _canvas = new() { Location = new Point(0, 0) };
    private readonly ToolTip _tips = new() { InitialDelay = 500, ReshowDelay = 200 };
    public EmptyBoard? Empty { get; private set; }

    public BoardView()
    {
        Ui.Prepare(this);
        AutoScroll = true;
        Controls.Add(_canvas);
        SetStyle(ControlStyles.ResizeRedraw, true);
        Resize += (_, _) => { if (_mode != null) Render(_mode); };
    }

    private RenderMode? _mode;

    public void Render(RenderMode mode)
    {
        _mode = mode;
        _tips.RemoveAll();
        Clear(_canvas);
        Empty?.Dispose();
        Empty = null;
        var space = mode.Document.Spaces.FirstOrDefault(s => s.Id == mode.SpaceId) ?? mode.Document.Spaces.FirstOrDefault(s => s.IsMain);
        if (space == null) return;
        var groups = space.Groups.Where(g => mode.OnlyGroupId == null || g.Id == mode.OnlyGroupId).ToList();
        if (groups.Count == 0)
        {
            Empty = new EmptyBoard(mode.Desk);
            Empty.Dock = DockStyle.Fill;
            Controls.Add(Empty);
            Empty.BringToFront();
            _canvas.Visible = false;
            return;
        }
        _canvas.Visible = true;
        if (Empty != null) Empty.Visible = false;
        var theme = mode.Desk.Theme;
        var available = Math.Max(220, ClientSize.Width - theme.Pad * 2);
        int cols;
        int colWidth;
        if (mode.SingleColumn)
        {
            cols = 1;
            colWidth = Math.Min(680, available);
        }
        else if (mode.Desk.Appearance.Columns == ColumnLayout.Spread)
        {
            cols = Math.Max(1, mode.Desk.Appearance.ColumnCount);
            colWidth = Math.Max(168, (available - theme.Gap * (cols - 1)) / cols);
        }
        else
        {
            colWidth = Math.Max(168, mode.Desk.Appearance.FixedColumnWidth);
            cols = Math.Max(1, (available + theme.Gap) / (colWidth + theme.Gap));
        }

        var tiles = new List<Control>();
        for (var i = 0; i < groups.Count; i++)
        {
            var column = new GroupColumn(mode.Desk, groups[i], space.Id, i, space.Folded);
            foreach (var pill in column.Pills)
                _tips.SetToolTip(pill, column.TipFor(pill.Bookmark));
            tiles.Add(column);
        }
        if (mode.OnlyGroupId == null)
            tiles.Add(new NewGroupTile(mode.Desk));

        var heights = new int[tiles.Count];
        for (var i = 0; i < tiles.Count; i++)
        {
            heights[i] = tiles[i] switch
            {
                GroupColumn column => column.Arrange(colWidth),
                NewGroupTile tile => tile.Arrange(colWidth),
                _ => 40
            };
            _canvas.Controls.Add(tiles[i]);
        }
        var rows = (int)Math.Ceiling(tiles.Count / (double)cols);
        var rowHeight = new int[Math.Max(1, rows)];
        for (var i = 0; i < tiles.Count; i++)
            rowHeight[i / cols] = Math.Max(rowHeight[i / cols], heights[i]);
        var y = theme.Pad;
        for (var row = 0; row < rows; row++)
        {
            var x = mode.SingleColumn ? theme.Pad : theme.Pad;
            for (var col = 0; col < cols; col++)
            {
                var index = row * cols + col;
                if (index >= tiles.Count) break;
                tiles[index].SetBounds(x, y, colWidth, heights[index]);
                x += colWidth + theme.Gap;
            }
            y += rowHeight[row] + theme.Gap;
        }
        var contentWidth = theme.Pad * 2 + cols * colWidth + Math.Max(0, cols - 1) * theme.Gap;
        _canvas.Size = new Size(Math.Max(contentWidth, ClientSize.Width), y + theme.Pad);
        _canvas.BackColor = theme.Page;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_mode == null) e.Graphics.Clear(BackColor);
        else Palette.PaintBackdrop(e.Graphics, ClientRectangle, _mode.Desk.Theme);
    }

    private static void Clear(Control parent)
    {
        while (parent.Controls.Count > 0)
        {
            var child = parent.Controls[0];
            parent.Controls.RemoveAt(0);
            child.Dispose();
        }
    }
}

internal sealed class RenderMode
{
    public required TabzDocument Document { get; init; }
    public required string SpaceId { get; init; }
    public required IDesk Desk { get; init; }
    public string? OnlyGroupId { get; init; }
    public bool SingleColumn { get; init; }
}

internal sealed class EmptyBoard : Panel
{
    public EmptyBoard(IDesk desk)
    {
        var theme = desk.Theme;
        BackColor = theme.Page;
        var title = new Label
        {
            Text = "Nothing in this space yet.",
            AutoSize = true,
            Font = new Font(theme.Family, 16f, FontStyle.Regular, GraphicsUnit.Point),
            ForeColor = theme.Ink,
            BackColor = theme.Page
        };
        var body = new Label
        {
            Text = "Add a group, or start from a template.",
            AutoSize = true,
            Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point),
            ForeColor = theme.Muted,
            BackColor = theme.Page
        };
        var add = new QuietButton { Label = "New group", Primary = true, Theme = theme, Width = 120, Height = 36 };
        var templates = new QuietButton { Label = "Browse templates", Theme = theme, Width = 150, Height = 36 };
        add.Click += (_, _) => desk.NewGroup();
        templates.Click += (_, _) =>
        {
            if (FindForm() is MainForm form) form.ShowTemplates();
        };
        Controls.Add(title);
        Controls.Add(body);
        Controls.Add(add);
        Controls.Add(templates);
        Resize += (_, _) =>
        {
            var w = Math.Max(320, ClientSize.Width);
            title.Location = new Point((w - title.Width) / 2, Math.Max(40, ClientSize.Height / 2 - 70));
            body.Location = new Point((w - body.Width) / 2, title.Bottom + 8);
            var row = add.Width + 10 + templates.Width;
            add.Location = new Point((w - row) / 2, body.Bottom + 18);
            templates.Location = new Point(add.Right + 10, add.Top);
        };
    }
}

internal sealed class NavPane : Panel
{
    public string? SelectedGroupId { get; private set; }
    public event Action<string>? SpaceChosen;
    public event Action<string?>? GroupChosen;
    public event Action? AddGroup;

    public NavPane()
    {
        Ui.Prepare(this);
        AutoScroll = true;
        Width = 248;
    }

    public void Render(TabzDocument document, string spaceId, Palette theme)
    {
        while (Controls.Count > 0)
        {
            var child = Controls[0];
            Controls.RemoveAt(0);
            child.Dispose();
        }
        BackColor = theme.Dark ? Color.FromArgb(14, 14, 16) : Color.FromArgb(240, 240, 242);
        var y = 18;
        y = Heading(theme, "Spaces", y);
        foreach (var space in document.Spaces)
        {
            var id = space.Id;
            var active = id == spaceId;
            var button = Row(theme, space.Name, active);
            button.Click += (_, _) => SpaceChosen?.Invoke(id);
            button.SetBounds(12, y, Width - 28, 32);
            Controls.Add(button);
            y += 34;
        }
        y += 12;
        y = Heading(theme, "Groups", y);
        var all = Row(theme, "All groups", SelectedGroupId == null);
        all.Click += (_, _) => { SelectedGroupId = null; GroupChosen?.Invoke(null); };
        all.SetBounds(12, y, Width - 28, 32);
        Controls.Add(all);
        y += 34;
        var spaceGroups = document.Spaces.FirstOrDefault(s => s.Id == spaceId)?.Groups ?? new List<Group>();
        if (SelectedGroupId != null && spaceGroups.All(g => g.Id != SelectedGroupId))
            SelectedGroupId = null;
        foreach (var group in spaceGroups)
        {
            var id = group.Id;
            var button = Row(theme, group.Name, SelectedGroupId == id);
            button.Click += (_, _) => { SelectedGroupId = id; GroupChosen?.Invoke(id); };
            button.SetBounds(12, y, Width - 28, 32);
            Controls.Add(button);
            y += 34;
        }
        var add = new QuietButton { Label = "New group", Icon = IconKind.Plus, Theme = theme, Width = Width - 28, Height = 32 };
        add.Click += (_, _) => AddGroup?.Invoke();
        add.SetBounds(12, y + 6, Width - 28, 32);
        Controls.Add(add);
        AutoScrollMinSize = new Size(0, add.Bottom + 20);
    }

    private int Heading(Palette theme, string text, int y)
    {
        var label = new Label
        {
            Text = text.ToUpperInvariant(),
            AutoSize = false,
            ForeColor = theme.Faint,
            BackColor = BackColor,
            Font = new Font(theme.Family, 8f, FontStyle.Bold, GraphicsUnit.Point),
            Bounds = new Rectangle(20, y, Width - 32, 18)
        };
        Controls.Add(label);
        return y + 22;
    }

    private static QuietButton Row(Palette theme, string text, bool active)
    {
        return new QuietButton
        {
            Label = text,
            Theme = theme,
            Active = active,
            Ghost = !active,
            Flat = true,
            AlignLeft = true,
            QuietText = !active,
            Height = 32
        };
    }
}

internal static class Menus
{
    public static void Bookmark(Control owner, Point point, Bookmark bookmark, IDesk desk)
    {
        var menu = CalmMenu.Create(desk.Theme);
        menu.Items.Add(CalmMenu.Item("Open", () => desk.Activate(bookmark)));
        var copy = bookmark.Kind switch
        {
            BookmarkKind.Email => "Copy address",
            BookmarkKind.Web => "Copy link",
            _ => "Copy path"
        };
        menu.Items.Add(CalmMenu.Item(copy, () => desk.CopyBookmark(bookmark)));
        if (bookmark.Kind is BookmarkKind.File or BookmarkKind.Folder)
            menu.Items.Add(CalmMenu.Item("Reveal in Explorer", () => desk.Reveal(bookmark)));
        menu.Items.Add(CalmMenu.Item("Edit", () => desk.EditBookmark(bookmark)));
        var highlight = new ToolStripMenuItem("Highlight");
        highlight.DropDownItems.Add(CalmMenu.Item("None", () => desk.Highlight(bookmark.Id, null)));
        foreach (var color in PaletteColors.Highlights)
        {
            var chosen = color;
            highlight.DropDownItems.Add(CalmMenu.Item(PaletteColors.Label(chosen), () => desk.Highlight(bookmark.Id, chosen)));
        }
        menu.Items.Add(highlight);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(CalmMenu.Item("Delete", () => desk.DeleteBookmark(bookmark.Id)));
        menu.Show(owner, point);
    }

    public static void Group(Control owner, Point point, Group group, IDesk desk)
    {
        var menu = CalmMenu.Create(desk.Theme);
        menu.Items.Add(CalmMenu.Item("Rename", () => desk.RenameGroup(group.Id)));
        menu.Items.Add(CalmMenu.Item("New bookmark", () => desk.AddBookmark(group.Id, null)));
        menu.Items.Add(CalmMenu.Item("New subgroup", () => desk.AddSubgroup(group.Id)));
        menu.Items.Add(CalmMenu.Item("Open all", () => desk.OpenAllGroup(group.Id)));
        menu.Items.Add(CalmMenu.Item(group.Collapsed ? "Expand" : "Collapse", () => desk.ToggleGroup(group.Id)));
        menu.Items.Add(CalmMenu.Item("Select", () => desk.SelectGroup(group.Id)));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(CalmMenu.Item("Delete", () => desk.DeleteGroup(group.Id)));
        menu.Show(owner, point);
    }

    public static void Subgroup(Control owner, Point point, Subgroup subgroup, string groupId, IDesk desk)
    {
        var menu = CalmMenu.Create(desk.Theme);
        menu.Items.Add(CalmMenu.Item("Rename", () => desk.RenameSubgroup(subgroup.Id)));
        menu.Items.Add(CalmMenu.Item("New bookmark", () => desk.AddBookmark(groupId, subgroup.Id)));
        menu.Items.Add(CalmMenu.Item("Open all", () => desk.OpenAllSubgroup(subgroup.Id)));
        menu.Items.Add(CalmMenu.Item(subgroup.Collapsed ? "Expand" : "Collapse", () => desk.ToggleSubgroup(subgroup.Id)));
        var dots = new ToolStripMenuItem("Dot colour");
        foreach (var color in PaletteColors.Dots)
        {
            var chosen = color;
            dots.DropDownItems.Add(CalmMenu.Item(PaletteColors.Label(chosen), () => desk.SetDot(subgroup.Id, chosen)));
        }
        menu.Items.Add(dots);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(CalmMenu.Item("Delete", () => desk.DeleteSubgroup(subgroup.Id)));
        menu.Show(owner, point);
    }

    public static void Space(Control owner, Point point, Space space, Palette palette, Action rename, Action? delete)
    {
        var menu = CalmMenu.Create(palette);
        menu.Items.Add(CalmMenu.Item("Rename", rename));
        if (!space.IsMain && delete != null)
            menu.Items.Add(CalmMenu.Item("Delete", delete));
        menu.Show(owner, point);
    }
}
