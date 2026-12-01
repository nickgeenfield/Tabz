namespace Tabz.App;

internal enum IconKind
{
    None,
    Plus,
    Search,
    Settings,
    Board,
    Sidebar,
    Copy,
    ChevronDown,
    ChevronRight,
    Globe,
    File,
    Folder,
    Mail,
    Check
}

internal static class Icons
{
    public static void Draw(Graphics g, Rectangle bounds, IconKind kind, Color color, float weight = 1.35f)
    {
        if (kind == IconKind.None || bounds.Width < 4) return;
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        using var pen = new Pen(color, weight) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var fill = new SolidBrush(color);
        var r = bounds;
        float l = r.Left + 1.2f;
        float t = r.Top + 1.2f;
        float w = r.Width - 2.4f;
        float h = r.Height - 2.4f;
        float cx = r.Left + r.Width / 2f;
        float cy = r.Top + r.Height / 2f;
        switch (kind)
        {
            case IconKind.Plus:
                g.DrawLine(pen, cx, t + 1, cx, t + h - 1);
                g.DrawLine(pen, l + 1, cy, l + w - 1, cy);
                break;
            case IconKind.Search:
            {
                var rad = Math.Min(w, h) * 0.32f;
                g.DrawEllipse(pen, cx - rad - 1f, cy - rad - 1f, rad * 2, rad * 2);
                g.DrawLine(pen, cx + rad * 0.55f, cy + rad * 0.55f, l + w - 0.5f, t + h - 0.5f);
                break;
            }
            case IconKind.Settings:
                for (var i = 0; i < 3; i++)
                {
                    float y = t + 2.2f + i * (h / 3f);
                    g.DrawLine(pen, l, y, l + w, y);
                    float knob = l + (i == 1 ? w * 0.62f : w * 0.32f);
                    g.FillEllipse(fill, knob - 2.1f, y - 2.1f, 4.2f, 4.2f);
                }
                break;
            case IconKind.Board:
            {
                float gap = 1.6f;
                float cw = (w - gap) / 2f;
                float ch = (h - gap) / 2f;
                using var card = new Pen(color, 1.2f);
                g.DrawRectangle(card, l, t, cw, ch);
                g.DrawRectangle(card, l + cw + gap, t, cw, ch);
                g.DrawRectangle(card, l, t + ch + gap, cw, ch);
                g.DrawRectangle(card, l + cw + gap, t + ch + gap, cw, ch);
                break;
            }
            case IconKind.Sidebar:
            {
                using var card = new Pen(color, 1.2f);
                g.DrawRectangle(card, l, t, w, h);
                g.DrawLine(card, l + w * 0.34f, t, l + w * 0.34f, t + h);
                break;
            }
            case IconKind.Copy:
                g.DrawRectangle(pen, l + w * 0.32f, t + 0.4f, w * 0.58f, h * 0.62f);
                g.DrawRectangle(pen, l + 0.4f, t + h * 0.28f, w * 0.58f, h * 0.62f);
                break;
            case IconKind.ChevronDown:
                g.DrawLines(pen, new[]
                {
                    new PointF(l + 1, cy - 2f),
                    new PointF(cx, cy + 2.4f),
                    new PointF(l + w - 1, cy - 2f)
                });
                break;
            case IconKind.ChevronRight:
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - 2f, t + 1),
                    new PointF(cx + 2.4f, cy),
                    new PointF(cx - 2f, t + h - 1)
                });
                break;
            case IconKind.Globe:
                g.DrawEllipse(pen, l, t, w, h);
                g.DrawEllipse(pen, cx - w * 0.18f, t, w * 0.36f, h);
                g.DrawLine(pen, l, cy, l + w, cy);
                break;
            case IconKind.File:
                g.DrawLines(pen, new[]
                {
                    new PointF(l + 1, t),
                    new PointF(l + w * 0.62f, t),
                    new PointF(l + w, t + h * 0.28f),
                    new PointF(l + w, t + h),
                    new PointF(l + 1, t + h),
                    new PointF(l + 1, t)
                });
                g.DrawLine(pen, l + w * 0.62f, t, l + w * 0.62f, t + h * 0.28f);
                g.DrawLine(pen, l + w * 0.62f, t + h * 0.28f, l + w, t + h * 0.28f);
                break;
            case IconKind.Folder:
                g.DrawLines(pen, new[]
                {
                    new PointF(l, t + h * 0.28f),
                    new PointF(l, t + h),
                    new PointF(l + w, t + h),
                    new PointF(l + w, t + h * 0.38f),
                    new PointF(l + w * 0.46f, t + h * 0.38f),
                    new PointF(l + w * 0.36f, t + h * 0.16f),
                    new PointF(l, t + h * 0.16f),
                    new PointF(l, t + h * 0.28f)
                });
                break;
            case IconKind.Mail:
                g.DrawRectangle(pen, l, t + h * 0.18f, w, h * 0.7f);
                g.DrawLines(pen, new[]
                {
                    new PointF(l, t + h * 0.22f),
                    new PointF(cx, cy + 1f),
                    new PointF(l + w, t + h * 0.22f)
                });
                break;
            case IconKind.Check:
                g.DrawLines(pen, new[]
                {
                    new PointF(l + 1, cy),
                    new PointF(cx - 1f, t + h - 2f),
                    new PointF(l + w - 1, t + 2f)
                });
                break;
        }
        g.Restore(state);
    }

    public static IconKind For(Bookmark bookmark) => bookmark.Kind switch
    {
        BookmarkKind.File => IconKind.File,
        BookmarkKind.Folder => IconKind.Folder,
        BookmarkKind.Email => IconKind.Mail,
        _ => IconKind.Globe
    };
}

internal static class Geo
{
    public static GraphicsPath Round(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0.5f || bounds.Width < 2 || bounds.Height < 2)
        {
            path.AddRectangle(bounds);
            return path;
        }
        var d = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
