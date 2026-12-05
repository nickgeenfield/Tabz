namespace Tabz.App;

internal interface IDesk
{
    Palette Theme { get; }
    AppearanceSettings Appearance { get; }
    bool Bulk { get; }
    string? FocusId { get; }
    bool IsBookmarkSelected(string id);
    bool IsGroupSelected(string id);
    Image? PeekFavicon(string? url);
    void WantFavicon(string url, Control owner, Action<Image?> ready);
    void Activate(Bookmark bookmark);
    void CopyBookmark(Bookmark bookmark);
    void EditBookmark(Bookmark bookmark);
    void DeleteBookmark(string id);
    void Reveal(Bookmark bookmark);
    void Highlight(string id, string? color);
    void SetGroupColor(string id, string? color);
    void OpenAllGroup(string groupId);
    void OpenAllSubgroup(string subgroupId);
    void ToggleGroup(string id);
    void ToggleSubgroup(string id);
    void RenameGroup(string id);
    void RenameSubgroup(string id);
    void DeleteGroup(string id);
    void DeleteSubgroup(string id);
    void AddBookmark(string groupId, string? subgroupId);
    void AddSubgroup(string groupId);
    void SetDot(string subgroupId, string color);
    void SelectBookmark(string id);
    void SelectGroup(string id);
    void Focus(string id);
    void DropBookmark(string bookmarkId, string groupId, string? subgroupId, int index);
    void MoveBookmarkToSpace(string bookmarkId, string spaceId);
    void MoveGroupOntoSpace(string groupId, string spaceId);
    bool GroupFlows(string groupId);
    bool SpaceFlows();
    void ToggleGroupFlow(string groupId);
    void ToggleSpaceFlow();
    void DropGroup(string groupId, int index);
    void DropSubgroup(string subgroupId, int index);
    void MoveBookmarkToGroup(string bookmarkId, string groupId);
    void NewGroup();
    void SetPastel(string id);
    void SetGradient(string id);
    void SetPattern(BackgroundStyle style);
    void SetImageFit(ImageFit fit);
    void PickBackgroundImage();
    void ClearBackgroundImage();
    WorkMode Mode { get; }
    string SearchQuery { get; }
    void DismissSearch();
    void CopyGroup(string groupId);
    void NewSpace();
    void OpenStyling();
    void MoveBookmark(string bookmarkId);
    void OfferMoveGroup(string groupId);
    void PromoteSubgroup(string subgroupId);
    void MoveSubgroupTo(string subgroupId, string groupId);
    void MoveSubgroup(string subgroupId);
    void PasteInto(string? groupId, string? subgroupId);
}

internal readonly record struct Payload(string Kind, string A, string B)
{
    public static void Start(Control control, string kind, string a, string b = "") =>
        control.DoDragDrop(kind + "|" + a + "|" + b, DragDropEffects.Move);

    public static bool TryRead(DragEventArgs e, out Payload payload)
    {
        payload = default;
        if (e.Data == null) return false;
        string? text = null;
        if (e.Data.GetDataPresent(DataFormats.UnicodeText))
            text = e.Data.GetData(DataFormats.UnicodeText) as string;
        else if (e.Data.GetDataPresent(DataFormats.Text))
            text = e.Data.GetData(DataFormats.Text) as string;
        if (string.IsNullOrEmpty(text)) return false;
        var parts = text.Split('|');
        if (parts.Length < 2) return false;
        payload = new Payload(parts[0], parts[1], parts.Length > 2 ? parts[2] : "");
        return true;
    }
}

internal class QuietButton : Control, IButtonControl
{
    private bool _hover;
    private bool _down;

    public QuietButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable | ControlStyles.Opaque, true);
        Cursor = Cursors.Hand;
        TabStop = false;
        Height = 32;
        TabStop = true;
    }

    public string Label { get; set; } = "";
    public IconKind Icon { get; set; }
    public string? Art { get; set; }
    public bool Bare { get; set; }
    public float IconOpacity { get; set; } = 1f;
    public bool Primary { get; set; }
    private bool _outlined;
    public bool Outlined
    {
        get => _outlined;
        set
        {
            if (_outlined == value) return;
            _outlined = value;
            if (value) LiveAccent.Watch(this);
            Invalidate();
        }
    }
    public bool ShowTick { get; set; } = true;
    private bool _active;
    public bool Active
    {
        get => _active;
        set
        {
            if (_active == value) return;
            _active = value;
            Invalidate();
        }
    }
    public bool Ghost { get; set; } = true;
    public bool Flat { get; set; }
    public bool AlignLeft { get; set; }
    public bool QuietText { get; set; }
    public bool Soft { get; set; }
    public Palette? Theme { get; set; }
    public DialogResult DialogResult { get; set; } = DialogResult.None;

    public void NotifyDefault(bool value)
    {
    }

    public void PerformClick() => OnClick(EventArgs.Empty);

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _down = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) _down = true;
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _down = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            e.Handled = true;
            OnClick(EventArgs.Empty);
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (DialogResult == DialogResult.None) return;
        var form = FindForm();
        if (form != null) form.DialogResult = DialogResult;
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (Parent != null) BackColor = Parent.BackColor;
    }

    protected override void OnParentBackColorChanged(EventArgs e)
    {
        base.OnParentBackColorChanged(e);
        if (Parent != null) BackColor = Parent.BackColor;
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var page = Parent?.BackColor ?? Theme?.Page ?? SystemColors.Control;
        e.Graphics.SmoothingMode = SmoothingMode.None;
        using var brush = new SolidBrush(page);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = Theme;
        var g = e.Graphics;
        var page = Parent?.BackColor ?? theme?.Page ?? SystemColors.Control;
        g.SmoothingMode = SmoothingMode.None;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        using (var wash = new SolidBrush(page))
            g.FillRectangle(wash, ClientRectangle);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        if (Bare)
        {
            DrawIcon(g, theme, OpacityInk(theme?.Ink ?? SystemColors.ControlText));
            return;
        }
        if (Outlined)
        {
            PaintOutlined(g, theme);
            return;
        }
        var fill = page;
        var border = theme?.Line ?? SystemColors.ControlDark;
        var ink = theme?.Ink ?? SystemColors.ControlText;
        var filled = Primary || Active || _hover || _down || !Flat;
        if (Primary || (Active && !Soft))
        {
            fill = theme?.Chip ?? Color.FromArgb(232, 234, 238);
            ink = theme?.ChipText ?? Color.FromArgb(31, 35, 40);
            border = theme?.ChipBorder ?? Color.FromArgb(207, 212, 220);
        }
        else if (Active && Soft)
        {
            fill = theme?.SoftFill ?? Color.FromArgb(232, 233, 236);
            ink = theme?.Ink ?? SystemColors.ControlText;
            border = theme?.Line ?? SystemColors.ControlDark;
        }
        else if (_hover || _down)
        {
            fill = theme?.Hover ?? SystemColors.ControlLight;
        }
        else if (!Ghost && !Flat)
        {
            fill = theme?.Pill ?? Color.White;
        }
        if (!Primary && !(Active && Soft) && !Active && QuietText && theme != null) ink = theme.Muted;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        var radius = Icon != IconKind.None && Label.Length == 0 ? Height / 2f : (Primary || Active ? Height / 2f : theme?.Radius ?? 8);
        using (var path = Geo.Round(rect, radius))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(border))
        {
            if (filled) g.FillPath(brush, path);
            if (filled && !Primary && !Active && !Flat) g.DrawPath(pen, path);
        }
        DrawIcon(g, theme, OpacityInk(ink));
    }

    private void PaintOutlined(Graphics g, Palette? theme)
    {
        var dark = theme?.Dark ?? false;
        var accent = LiveAccent.Color;
        var face = AccentChrome.Face(dark, _hover, _down, new AccentRgb(accent.R, accent.G, accent.B));
        var fill = Color.FromArgb(face.R, face.G, face.B);
        var inkRgb = AccentChrome.Text(dark);
        var ink = Color.FromArgb(inkRgb.R, inkRgb.G, inkRgb.B);
        var rect = new RectangleF(1.25f, 1.25f, Math.Max(2f, Width - 2.5f), Math.Max(2f, Height - 2.5f));
        var radius = rect.Height / 2f;
        using var path = Geo.Round(rect, radius);
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(accent, 2f)
        {
            Alignment = PenAlignment.Inset,
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.FillPath(brush, path);
        g.DrawPath(pen, path);
        if (ShowTick)
            DrawIcon(g, theme, ink, IconKind.Tick, accent);
        else
            DrawIcon(g, theme, ink);
    }

    private Color OpacityInk(Color ink)
    {
        var alpha = (int)Math.Clamp(IconOpacity * 255f, 0, 255);
        return Color.FromArgb(alpha, ink);
    }

    private void DrawIcon(Graphics g, Palette? theme, Color ink, IconKind? iconOverride = null, Color? iconInk = null)
    {
        var font = theme?.Ui ?? Font;
        var kind = iconOverride ?? Icon;
        var textWidth = Label.Length == 0 ? 0 : Ui.Measure(Label, font);
        var icon = kind == IconKind.None && string.IsNullOrEmpty(Art) ? 0 : 20;
        var gap = Label.Length > 0 && icon > 0 ? 6 : 0;
        var total = icon + gap + textWidth;
        var x = AlignLeft ? 12 : Math.Max(10, (Width - total) / 2);
        var art = iconOverride != null || string.IsNullOrEmpty(Art) || theme == null ? null : ToolbarArt.Get(Art, theme.Dark);
        if (art != null)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var box = new Rectangle(Label.Length == 0 ? (Width - 20) / 2 : x, (Height - 20) / 2, 20, 20);
            g.DrawImage(art, box);
            x = box.Right + gap;
        }
        else if (icon > 0)
        {
            Icons.Draw(g, new Rectangle(x, (Height - 16) / 2, 16, 16), kind, iconInk ?? ink, kind == IconKind.Tick ? 2.2f : 1.6f);
            x += icon + gap;
        }
        if (Label.Length > 0)
            DrawLabel(g, Label, font, new RectangleF(x, 2, Math.Max(10, Width - x - 10), Math.Max(10, Height - 4)), ink);
    }

    private static void DrawLabel(Graphics g, string text, Font font, RectangleF bounds, Color ink)
    {
        using var brush = new SolidBrush(ink);
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        g.DrawString(text, font, brush, bounds, format);
    }
}

internal static class CalmMenu
{
    public static ContextMenuStrip Create(Palette palette)
    {
        var menu = new ContextMenuStrip
        {
            Renderer = new ToolStripProfessionalRenderer(new CalmColors(palette)) { RoundedEdges = false },
            BackColor = palette.Pill,
            ForeColor = palette.Ink,
            Font = new Font(palette.Family, 9f, FontStyle.Regular, GraphicsUnit.Point),
            ShowImageMargin = false,
            Padding = new Padding(4, 4, 4, 4)
        };
        // Closed runs before ToolStripMenuItem.Click (see MenuSafety). Dispose afterwards.
        menu.Closed += (_, _) =>
        {
            var host = menu.SourceControl?.FindForm() ?? Form.ActiveForm;
            if (host != null && host.IsHandleCreated && !host.IsDisposed)
                host.BeginInvoke(new Action(() =>
                {
                    if (!menu.IsDisposed) menu.Dispose();
                }));
        };
        return menu;
    }

    public static ToolStripMenuItem Item(string text, Action click)
    {
        var item = new ToolStripMenuItem(text);
        item.Click += (_, _) => click();
        return item;
    }
}

internal sealed class CalmColors : ProfessionalColorTable
{
    private readonly Palette _palette;
    public CalmColors(Palette palette) => _palette = palette;
    public override Color MenuItemSelected => _palette.Hover;
    public override Color MenuItemSelectedGradientBegin => _palette.Hover;
    public override Color MenuItemSelectedGradientEnd => _palette.Hover;
    public override Color MenuItemPressedGradientBegin => _palette.Hover;
    public override Color MenuItemPressedGradientEnd => _palette.Hover;
    public override Color MenuItemBorder => _palette.Hover;
    public override Color MenuBorder => _palette.Line;
    public override Color ToolStripDropDownBackground => _palette.Pill;
    public override Color ImageMarginGradientBegin => _palette.Pill;
    public override Color ImageMarginGradientMiddle => _palette.Pill;
    public override Color ImageMarginGradientEnd => _palette.Pill;
    public override Color SeparatorDark => _palette.Line;
    public override Color SeparatorLight => _palette.Pill;
}

internal static class FocusSafe
{
    public static bool Can(Control? control) =>
        FocusGuard.CanActivate(
            control != null && !control.IsDisposed,
            control?.Visible == true && control.Parent is { Visible: true },
            control?.Enabled == true,
            control?.CanFocus == true);

    public static bool Focus(Control? control)
    {
        if (!Can(control)) return false;
        return control!.Focus();
    }

    public static void SelectAll(TextBoxBase? box)
    {
        if (!Focus(box) || box == null) return;
        box.SelectAll();
    }

    public static void Activate(ContainerControl host, Control? control)
    {
        if (host.IsDisposed || !host.IsHandleCreated) return;
        if (Can(control) && control != host)
            host.ActiveControl = control;
        else
            host.ActiveControl = null;
    }
}
