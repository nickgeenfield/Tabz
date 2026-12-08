namespace Tabz.App;

internal sealed class VirtualSurface : Control
{
    private readonly VScrollBar _bar = new() { Dock = DockStyle.Right, Width = 16 };
    private readonly System.Windows.Forms.Timer _motion = new() { Interval = 16 };
    private RenderMode? _mode;
    private VPage _page = new();
    private VGlyph? _hover;
    private VGlyph? _press;
    private Point? _down;
    private bool _dragged;
    private string? _dropGroup;
    private string? _spaceTarget;
    private DropMark? _mark;
    public Func<Point, string?>? QuerySpace { get; set; }
    public Action<string?>? HighlightSpace { get; set; }
    private float _hoverMix;
    private string? _hoverKey;
    private int _scroll;

    public VirtualSurface()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        AllowDrop = true;
        TabStop = true;
        _bar.Scroll += (_, _) => { _scroll = _bar.Value; Invalidate(); };
        Controls.Add(_bar);
        _motion.Tick += (_, _) => StepMotion();
    }

    public void Load(RenderMode mode)
    {
        _mode = mode;
        Relayout();
    }

    public void ApplyWheel(int delta)
    {
        SetScroll(ScrollMath.Move(_scroll, delta, MaxScroll()));
    }

    public void ResetScroll() => SetScroll(0);

    protected override void OnPaintBackground(PaintEventArgs e)
    {
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Relayout();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        Surface.Paint(g, this);
        if (_mode == null) return;
        var theme = _mode.Desk.Theme;
        var view = Viewport();
        if (_page.Glyphs.Count == 1 && _page.Glyphs[0].Part is "empty" or "nomatch")
        {
            var slot = _page.Glyphs[0];
            slot.W = Math.Max(1, ClientSize.Width - _bar.Width);
            slot.H = Math.Max(slot.H, ClientSize.Height);
            PaintEmpty(g, theme, slot.Part == "nomatch");
            return;
        }
        var mix = _mode.Desk.Appearance.Animations && !_mode.Desk.Appearance.ReducedMotion ? Motion.EaseOut(_hoverMix) : 1f;
        foreach (var glyph in VirtualBoard.Cull(_page.Glyphs, _scroll, view))
        {
            var y = glyph.Y - _scroll;
            var hot = _hover != null && _hover.Id == glyph.Id && _hover.Part == glyph.Part;
            PaintGlyph(g, theme, glyph, y, hot ? mix : 0f);
        }
        if (_mark is DropMark mark && string.IsNullOrEmpty(_spaceTarget))
        {
            var line = mark.Y - _scroll;
            using var pen = new Pen(theme.Ink, 2f);
            g.DrawLine(pen, mark.X, line, mark.X + mark.W, line);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var glyph = Hit(e.Location);
        var key = glyph == null ? null : glyph.Part + glyph.Id;
        if (key != _hoverKey)
        {
            _hoverKey = key;
            _hover = glyph;
            if (Animate()) _motion.Start();
            else { _hoverMix = key == null ? 0f : 1f; Invalidate(); }
        }
        if (_down is Point start && e.Button == MouseButtons.Left && !_dragged && _press != null
            && _press.Part is "link" or "group" or "sub"
            && DragMetrics.Passed(e.X - start.X, e.Y - start.Y))
        {
            _dragged = true;
            Capture = true;
            NoteSidebar(true);
        }
        if (_dragged)
        {
            var screen = PointToScreen(e.Location);
            var space = SpaceUnderPointer(screen);
            _spaceTarget = space;
            HighlightSpace?.Invoke(space);
            if (!string.IsNullOrEmpty(space))
            {
                _mark = null;
            }
            else
            {
                var site = VirtualBoard.ResolveDrop(_page.Glyphs, e.X, e.Y + _scroll);
                _dropGroup = site.GroupId;
                _mark = VirtualBoard.DropMarker(_page.Glyphs, e.X, e.Y + _scroll);
            }
            Invalidate();
        }
        Cursor = _mode?.Desk.Mode == WorkMode.Reorder ? Cursors.SizeAll : Cursors.Hand;
        base.OnMouseMove(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        _down = e.Location;
        _dragged = false;
        if (e.Button == MouseButtons.Left) Capture = true;
        _press = Hit(e.Location);
        if (_press != null && _mode != null)
            _mode.Desk.Focus(_press.Part == "link" ? _press.Id : _press.Part == "sub" ? _press.Id : _press.GroupId);
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        Capture = false;
        if (_mode == null) return;
        var glyph = _press;
        if (e.Button == MouseButtons.Right)
        {
            OpenMenu(glyph, e.Location);
            return;
        }
        if (e.Button == MouseButtons.Left && _dragged && glyph != null)
            CommitDrag(glyph, e.Location);
        else if (e.Button == MouseButtons.Left && !_dragged)
        {
            if (glyph == null) TryEmpty(e.Location);
            else Activate(glyph, e.Location);
        }
        HighlightSpace?.Invoke(null);
        NoteSidebar(false);
        _spaceTarget = null;
        _mark = null;
        _dragged = false;
        _press = null;
        base.OnMouseUp(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = null;
        _hoverKey = null;
        if (Animate()) _motion.Start();
        else Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        if (!Payload.TryRead(e, out var payload) || _mode == null)
        {
            e.Effect = DragDropEffects.None;
            return;
        }
        e.Effect = DragDropEffects.Move;
        var local = PointToClient(new Point(e.X, e.Y));
        var glyph = Hit(local);
        _dropGroup = glyph?.GroupId;
        _mark = VirtualBoard.DropMarker(_page.Glyphs, local.X, local.Y + _scroll);
        Invalidate();
        base.OnDragOver(e);
    }

    protected override void OnDragLeave(EventArgs e)
    {
        _mark = null;
        Invalidate();
        base.OnDragLeave(e);
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        _mark = null;
        if (_mode != null && Payload.TryRead(e, out var payload))
        {
            var local = PointToClient(new Point(e.X, e.Y));
            var glyph = Hit(local);
            var group = glyph?.GroupId ?? _dropGroup;
            if (!string.IsNullOrEmpty(group))
            {
                if (payload.Kind == "bookmark")
                    _mode.Desk.DropBookmark(payload.A, group, glyph?.SubgroupId, glyph?.Index ?? int.MaxValue);
                else if (payload.Kind == "group")
                    _mode.Desk.DropGroup(payload.B, glyph?.Index ?? int.MaxValue);
                else if (payload.Kind == "subgroup")
                    _mode.Desk.DropSubgroup(payload.B, glyph?.Index ?? int.MaxValue);
            }
        }
        Invalidate();
        base.OnDragDrop(e);
    }

    private void Relayout()
    {
        if (_mode == null) return;
        var space = _mode.Document.Spaces.FirstOrDefault(s => s.Id == _mode.SpaceId) ?? _mode.Document.Spaces.FirstOrDefault(s => s.IsMain);
        var groups = new List<VGroup>();
        if (space != null)
        {
            foreach (var group in space.Groups.Where(g => _mode.OnlyGroupId == null || g.Id == _mode.OnlyGroupId))
                groups.Add(Map(group, space.Folded, FlowRules.Shows(space.Flow, group.Flow, group.HoldColumn)));
        }
        var width = Math.Max(160, ClientSize.Width - _bar.Width);
        var appearance = _mode.Desk.Appearance;
        _page = VirtualBoard.Compose(
            groups,
            width,
            Math.Max(168, appearance.FixedColumnWidth),
            Math.Clamp(appearance.ColumnGap, 4, 96),
            _mode.Desk.Theme.Pad,
            _mode.SingleColumn,
            _mode.OnlyGroupId == null,
            _mode.Desk.Mode == WorkMode.Bulk,
            _mode.Desk.SearchQuery,
            _mode.Desk.Theme.PillHeight,
            RowMetrics.Normalize(appearance.RowGap));
        var max = ScrollMath.Max(_page.ContentHeight, Math.Max(1, ClientSize.Height));
        _bar.Visible = max > 0;
        _bar.LargeChange = Math.Max(1, ClientSize.Height);
        _bar.SmallChange = 48;
        _bar.Maximum = max + _bar.LargeChange - 1;
        if (_scroll > max) _scroll = max;
        _bar.Value = Math.Clamp(_scroll, _bar.Minimum, Math.Max(_bar.Minimum, _bar.Maximum - _bar.LargeChange + 1));
        if (_page.Glyphs.Count == 1 && _page.Glyphs[0].Part is "empty" or "nomatch")
        {
            _page.Glyphs[0].W = Math.Max(1, ClientSize.Width - _bar.Width);
            _page.Glyphs[0].H = Math.Max(280, ClientSize.Height);
        }
        Invalidate();
    }

    private static VGroup Map(Group group, bool folded, bool flow)
    {
        var copy = new VGroup { Id = group.Id, Name = group.Name, Color = group.Color, Collapsed = folded || group.Collapsed, Flow = flow };
        foreach (var bookmark in group.Bookmarks) copy.Links.Add(MapLink(bookmark));
        foreach (var sub in group.Subgroups)
        {
            var item = new VSub { Id = sub.Id, Name = sub.Name, Dot = sub.DotColor, Collapsed = sub.Collapsed };
            foreach (var bookmark in sub.Bookmarks) item.Links.Add(MapLink(bookmark));
            copy.Subs.Add(item);
        }
        return copy;
    }

    private static VLink MapLink(Bookmark bookmark) => new()
    {
        Id = bookmark.Id,
        Title = bookmark.Title,
        Kind = bookmark.Kind,
        Url = bookmark.Url,
        Path = bookmark.Path,
        Email = bookmark.EmailTo,
        Highlight = bookmark.Highlight
    };

    private int Viewport() => Math.Max(1, ClientSize.Height);
    private int MaxScroll() => ScrollMath.Max(_page.ContentHeight, Viewport());

    private void SetScroll(int value)
    {
        var max = MaxScroll();
        _scroll = Math.Clamp(value, 0, max);
        if (_bar.Visible)
        {
            var limit = Math.Max(_bar.Minimum, _bar.Maximum - _bar.LargeChange + 1);
            _bar.Value = Math.Clamp(_scroll, _bar.Minimum, limit);
        }
        Invalidate();
    }

    private VGlyph? Hit(Point point) => VirtualBoard.Hit(_page.Glyphs, point.X, point.Y + _scroll);

    private bool Animate() => _mode?.Desk.Appearance.Animations == true && _mode.Desk.Appearance.ReducedMotion == false;

    private void StepMotion()
    {
        var target = _hover == null ? 0f : 1f;
        _hoverMix += (target - _hoverMix) * 0.35f;
        if (Math.Abs(target - _hoverMix) < 0.02f)
        {
            _hoverMix = target;
            if (target == 0f || target == 1f) _motion.Stop();
        }
        Invalidate();
    }

    private void PaintGlyph(Graphics g, Palette theme, VGlyph glyph, int y, float hot)
    {
            var rowGap = glyph.Part == "link" ? RowMetrics.Normalize(_mode?.Desk.Appearance.RowGap ?? RowMetrics.DefaultGap) : 4;
            var rect = new Rectangle(glyph.X, y, Math.Max(10, glyph.W - 8), Math.Max(16, glyph.H - rowGap));
        if (glyph.Part == "link")
        {
            var selected = _mode!.Desk.IsBookmarkSelected(glyph.Id);
            var back = string.IsNullOrEmpty(glyph.Detail) ? theme.Pill : theme.Tint(glyph.Detail).Back;
            if (hot > 0.01f && string.IsNullOrEmpty(glyph.Detail))
                back = Blend(theme.Pill, theme.PillHover, hot);
            if (selected) back = theme.Dark ? Color.FromArgb(36, 44, 58) : Color.FromArgb(232, 240, 248);
            using var path = Geo.Round(rect, theme.Radius);
            using var fill = new SolidBrush(back);
            using var pen = new Pen(selected ? Color.FromArgb(96, 140, 196) : theme.PillBorder);
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
            var bookmark = FindBookmark(glyph.Id);
            var icon = new Rectangle(rect.X + 8, rect.Y + (rect.Height - 16) / 2, 16, 16);
            var mode = _mode.Desk.Appearance.Icons;
            var shell = bookmark != null && BookmarkArt.TryDrawShell(g, icon, bookmark.Kind, bookmark.Path, DeviceDpi, this);
            var favicon = !shell && bookmark != null && BookmarkIcons.DrawFavicon(mode) ? _mode.Desk.PeekFavicon(bookmark.Url) : null;
            if (!shell && favicon != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(favicon, icon);
            }
            else if (!shell && bookmark != null) Icons.Draw(g, icon, Icons.For(bookmark), theme.Muted, 1.4f);
            var copy = hot > 0.4f || (_mode.Desk.Appearance.ShowCopyButtons);
            if (copy)
            {
                var art = ToolbarArt.Get("copy", theme.Dark);
                var box = new Rectangle(rect.Right - 22, rect.Y + (rect.Height - 16) / 2, 16, 16);
                if (art != null) g.DrawImage(art, box);
            }
            TextRenderer.DrawText(g, glyph.Text, theme.Ui, new Rectangle(icon.Right + 8, rect.Y, Math.Max(8, rect.Width - 56), rect.Height), theme.Ink, Ui.TextFlags);
            if (bookmark != null && !shell && favicon == null && BookmarkIcons.FetchFavicon(mode, bookmark.Kind))
                _mode.Desk.WantFavicon(bookmark.Url, this, _ => { });
            return;
        }
        if (glyph.Part is "group" or "sub")
        {
            if (hot > 0.01f)
            {
                using var wash = new SolidBrush(Color.FromArgb((int)(28 * hot), theme.Ink));
                g.FillRectangle(wash, rect);
            }
            var collapsed = glyph.Part == "group"
                ? FindGroup(glyph.Id)?.Collapsed == true
                : FindSub(glyph.Id)?.Collapsed == true;
            var scale = Math.Max(1f, DeviceDpi / 96f);
            var marks = GroupHeaderLayout.Measure(scale, rect.X + 2, rect.Y, rect.Width - 4, rect.Height, glyph.Part == "group" && GroupHeaderLayout.ShowsDot(glyph.Detail));
            if (glyph.Part == "group")
            {
                Icons.Draw(g, new Rectangle(marks.Chevron.X, marks.Chevron.Y, marks.Chevron.Width, marks.Chevron.Height), collapsed ? IconKind.ChevronRight : IconKind.ChevronUp, theme.Faint, 1.6f);
                if (marks.ShowDot)
                {
                    using var dot = new SolidBrush(theme.Dot(glyph.Detail));
                    g.FillEllipse(dot, marks.Dot.X, marks.Dot.Y, marks.Dot.Width, marks.Dot.Height);
                }
            }
            else if (!string.IsNullOrEmpty(glyph.Detail))
            {
                using var dot = new SolidBrush(theme.Dot(glyph.Detail));
                g.FillEllipse(dot, rect.X + 8, rect.Y + (rect.Height - 8) / 2, 8, 8);
            }
            var textX = glyph.Part == "group" ? marks.Title.X : rect.X + 22;
            TextRenderer.DrawText(g, glyph.Text, glyph.Part == "group" ? theme.Strong : theme.Small, new Rectangle(textX, rect.Y, Math.Max(8, rect.Right - textX), rect.Height), theme.Ink, Ui.TextFlags);
            if (theme.TitleStyle == GroupTitleStyle.Underlined && glyph.Part == "group")
            {
                var underline = Math.Min(rect.Width - 30, Ui.Measure(glyph.Text, theme.Strong) + 4);
                using var pen = new Pen(theme.Muted, 1.4f);
                g.DrawLine(pen, textX, rect.Bottom - 4, textX + underline, rect.Bottom - 4);
            }
            return;
        }
        TextRenderer.DrawText(g, glyph.Part == "fresh" ? "+  New group" : "+  Add New", theme.Ui, rect, hot > 0.2f ? theme.Ink : theme.Faint, Ui.TextFlags);
    }

    private void PaintEmpty(Graphics g, Palette theme, bool searching)
    {
        var scale = Math.Max(1f, DeviceDpi / 96f);
        var slots = EmptySpaceLayout.Measure(scale, Math.Max(1, ClientSize.Width - _bar.Width), Math.Max(1, ClientSize.Height));
        foreach (var slot in slots)
        {
            var rect = new Rectangle(slot.Bounds.X, slot.Bounds.Y, slot.Bounds.Width, slot.Bounds.Height);
            var text = slot.Name switch
            {
                "heading" => searching ? "No bookmarks match" : "Nothing in this space yet",
                "subtitle" => searching ? "Try another word, or clear the search." : "Add a group, or bring in bookmarks you already have.",
                "add" => "+ Add group",
                _ => "Import bookmarks"
            };
            if (slot.Name is "add" or "import")
            {
                if (searching) continue;
                using var path = Geo.Round(rect, rect.Height / 2f);
                using var fill = new SolidBrush(theme.Chip);
                using var pen = new Pen(theme.ChipBorder);
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
            var font = slot.Name == "heading" ? theme.Strong : theme.Ui;
            TextRenderer.DrawText(g, text, font, rect, theme.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
    }

    private void Activate(VGlyph glyph, Point point)
    {
        var desk = _mode!.Desk;
        if (glyph.Part == "empty" || glyph.Part == "nomatch")
        {
            TryEmpty(point);
            return;
        }
        if (glyph.Part == "fresh") { desk.NewGroup(); return; }
        if (glyph.Part == "add") { desk.AddBookmark(glyph.GroupId, null); return; }
        if (glyph.Part == "group")
        {
            if (desk.Mode == WorkMode.Edit) desk.RenameGroup(glyph.Id);
            else if (desk.Mode == WorkMode.Bulk) desk.SelectGroup(glyph.Id);
            else desk.ToggleGroup(glyph.Id);
            return;
        }
        if (glyph.Part == "sub")
        {
            if (desk.Mode == WorkMode.Edit) desk.RenameSubgroup(glyph.Id);
            else desk.ToggleSubgroup(glyph.Id);
            return;
        }
        var bookmark = FindBookmark(glyph.Id);
        if (bookmark == null) return;
        var copy = point.X > glyph.X + glyph.W - 36;
        if (copy && (_hoverMix > 0.4f || desk.Appearance.ShowCopyButtons)) { desk.CopyBookmark(bookmark); return; }
        if (desk.Mode == WorkMode.Bulk) desk.SelectBookmark(bookmark.Id);
        else if (desk.Mode == WorkMode.Edit) desk.EditBookmark(bookmark);
        else desk.Activate(bookmark);
    }

    private void TryEmpty(Point point)
    {
        var desk = _mode!.Desk;
        var searching = _page.Glyphs.Count == 1 && _page.Glyphs[0].Part == "nomatch";
        var action = EmptyActions.Hit(Math.Max(1f, DeviceDpi / 96f), Math.Max(1, ClientSize.Width - _bar.Width), Math.Max(1, ClientSize.Height), point.X, point.Y, searching);
        if (action == "add") desk.NewGroup();
        else if (action == "import" && FindForm() is MainForm form) form.ImportBookmarks();
        else desk.DismissSearch();
    }

    private void CommitDrag(VGlyph source, Point point)
    {
        var desk = _mode!.Desk;
        var space = SpaceUnderPointer(PointToScreen(point));
        if (!string.IsNullOrEmpty(space) && source.Part == "link")
            desk.MoveBookmarkToSpace(source.Id, space);
        else if (!string.IsNullOrEmpty(space) && source.Part == "group")
            desk.MoveGroupOntoSpace(source.Id, space);
        else
        {
            var site = VirtualBoard.ResolveDrop(_page.Glyphs, point.X, point.Y + _scroll);
            if (source.Part == "link" && !string.IsNullOrEmpty(site.GroupId))
                desk.DropBookmark(source.Id, site.GroupId, site.SubgroupId, site.BookmarkIndex);
            else if (source.Part == "group")
                desk.DropGroup(source.Id, site.GroupIndex);
            else if (source.Part == "sub" && !string.IsNullOrEmpty(site.GroupId))
                desk.MoveSubgroupTo(source.Id, site.GroupId);
        }
        _mark = null;
        _spaceTarget = null;
    }

    private string? SpaceUnderPointer(Point screen)
    {
        if (_press?.Part is not ("link" or "group")) return null;
        var space = QuerySpace?.Invoke(screen);
        if (string.IsNullOrEmpty(space) || space == _mode?.SpaceId) return null;
        return space;
    }

    private void NoteSidebar(bool dragging)
    {
        var form = FindForm();
        if (form == null) return;
        void Walk(Control control)
        {
            if (control is SideSurface side) side.NoteBoardDrag(dragging);
            foreach (Control child in control.Controls) Walk(child);
        }
        Walk(form);
    }

    private void OpenMenu(VGlyph? glyph, Point point)
    {
        var desk = _mode!.Desk;
        if (glyph == null || glyph.Part is "empty" or "nomatch")
        {
            var menu = CalmMenu.Create(desk.Theme);
            menu.Items.Add(CalmMenu.Item("New group", () => desk.NewGroup()));
            menu.Items.Add(CalmMenu.Item("Paste bookmark", () => desk.PasteInto(null, null)));
            menu.Items.Add(CalmMenu.Item("Import bookmarks", () => { if (FindForm() is MainForm form) form.ImportBookmarks(); }));
            menu.Show(this, point);
            return;
        }
        if (glyph.Part == "link")
        {
            var bookmark = FindBookmark(glyph.Id);
            if (bookmark != null) Menus.Bookmark(this, point, bookmark, desk);
        }
        else if (glyph.Part == "group")
        {
            var group = FindGroup(glyph.Id);
            if (group != null) Menus.Group(this, point, group, desk);
        }
        else if (glyph.Part == "sub")
        {
            var sub = FindSub(glyph.Id);
            if (sub != null) Menus.Subgroup(this, point, sub, glyph.GroupId, desk);
        }
    }

    private Bookmark? FindBookmark(string id) =>
        _mode?.Document.Spaces.SelectMany(s => s.Groups).SelectMany(g => g.Bookmarks.Concat(g.Subgroups.SelectMany(s => s.Bookmarks))).FirstOrDefault(b => b.Id == id);

    private Group? FindGroup(string id) =>
        _mode?.Document.Spaces.SelectMany(s => s.Groups).FirstOrDefault(g => g.Id == id);

    private Subgroup? FindSub(string id) =>
        _mode?.Document.Spaces.SelectMany(s => s.Groups).SelectMany(g => g.Subgroups).FirstOrDefault(s => s.Id == id);

    private static Color Blend(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}

internal sealed class SideSurface : Control
{
    private readonly VScrollBar _bar = new() { Dock = DockStyle.Right };
    private IReadOnlyList<SideNav.Row> _rows = Array.Empty<SideNav.Row>();
    private int _scroll;
    private bool _boardDrag;
    private Palette? _theme;
    public event Action<string>? SpaceChosen;
    public event Action<string?>? GroupChosen;
    public event Action? AddGroup;

    public SideSurface()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        _bar.Scroll += (_, _) => { _scroll = _bar.Value; Invalidate(); };
        Controls.Add(_bar);
    }

    public void Load(TabzDocument document, string spaceId, string? groupId, Palette theme)
    {
        _theme = theme;
        BackColor = theme.Page;
        var space = document.Spaces.FirstOrDefault(s => s.Id == spaceId);
        var groups = space?.Groups.Select(g => (g.Id, g.Name, g.Color, g.Collapsed)).ToList() ?? new List<(string, string, string, bool)>();
        _rows = SideNav.Compose(document.Spaces.Select(s => (s.Id, s.Name)).ToList(), spaceId, groups, groupId);
        var max = ScrollMath.Max(SideNav.Height(_rows), Math.Max(1, ClientSize.Height));
        _bar.Visible = max > 0;
        _bar.LargeChange = Math.Max(1, ClientSize.Height);
        _bar.Maximum = max + _bar.LargeChange - 1;
        _scroll = Math.Clamp(_scroll, 0, max);
        Invalidate();
    }

    public void NoteBoardDrag(bool active)
    {
        if (_boardDrag == active) return;
        _boardDrag = active;
        Invalidate();
    }

    public void ApplyWheel(int delta) 
    {
        var max = ScrollMath.Max(SideNav.Height(_rows), Math.Max(1, ClientSize.Height));
        _scroll = ScrollMath.Move(_scroll, delta, max);
        if (_bar.Visible) _bar.Value = Math.Clamp(_scroll, _bar.Minimum, Math.Max(_bar.Minimum, _bar.Maximum - _bar.LargeChange + 1));
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        using var font = new Font(Font.FontFamily, 9.5f);
        using var label = new Font(Font, FontStyle.Bold);
        foreach (var row in SideNav.Cull(_rows, _scroll, ClientSize.Height))
        {
            var rect = new Rectangle(12, row.Y - _scroll, Math.Max(20, Width - 28), row.H);
            if (row.Active)
            {
                using var fill = new SolidBrush(Color.FromArgb(232, 233, 236));
                using var path = Geo.Round(rect, 8);
                g.FillPath(fill, path);
            }
            var face = row.Part == "label" ? label : font;
            var color = row.Part == "label" ? Color.FromArgb(140, 140, 146) : (_theme?.Ink ?? Color.FromArgb(31, 35, 40));
            var textRect = rect;
            if (row.Part == "group")
            {
                var scale = Math.Max(1f, DeviceDpi / 96f);
                var marks = GroupHeaderLayout.Measure(scale, rect.X, rect.Y, rect.Width, rect.Height, GroupHeaderLayout.ShowsDot(row.Color));
                Icons.Draw(g, new Rectangle(marks.Chevron.X, marks.Chevron.Y, marks.Chevron.Width, marks.Chevron.Height), row.Collapsed ? IconKind.ChevronRight : IconKind.ChevronUp, _theme?.Faint ?? Color.Gray, 1.6f);
                if (marks.ShowDot)
                {
                    using var dot = new SolidBrush(_theme?.Dot(row.Color) ?? Color.FromArgb(59, 130, 246));
                    g.FillEllipse(dot, marks.Dot.X, marks.Dot.Y, marks.Dot.Width, marks.Dot.Height);
                }
                textRect = new Rectangle(marks.Title.X, marks.Title.Y, marks.Title.Width, marks.Title.Height);
            }
            TextRenderer.DrawText(g, row.Text, face, textRect, color, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        var y = e.Y + _scroll;
        var row = _rows.LastOrDefault(item => y >= item.Y && y < item.Y + item.H);
        if (row == null) return;
        if (row.Part == "space") SpaceChosen?.Invoke(row.Id);
        else if (row.Part == "group") GroupChosen?.Invoke(row.Id);
        else if (row.Part == "all") GroupChosen?.Invoke(null);
        else if (row.Part == "add") AddGroup?.Invoke();
        base.OnMouseUp(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }
}

internal static class ToolbarArt
{
    private static readonly Dictionary<string, Image> Cache = new(StringComparer.Ordinal);

    public static Image? Get(string name, bool dark)
    {
        var key = (dark ? "dark." : "light.") + name;
        if (Cache.TryGetValue(key, out var image)) return image;
        var stream = typeof(ToolbarArt).Assembly.GetManifestResourceStream("Tabz.App.Toolbar." + key + ".png");
        if (stream == null) return null;
        image = Image.FromStream(stream);
        Cache[key] = image;
        return image;
    }
}
