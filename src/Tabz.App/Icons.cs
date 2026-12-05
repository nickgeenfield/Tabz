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
    ChevronUp,
    ChevronRight,
    ChevronLeft,
    Bookmark,
    Arrow,
    Pencil,
    Hand,
    Move,
    Sliders,
    Lock,
    Unlock,
    Palette,
    Sun,
    Globe,
    File,
    Folder,
    Mail,
    Check,
    Tick
}

internal static class Icons
{
    public static void Draw(Graphics g, Rectangle bounds, IconKind kind, Color color, float weight = 1.6f)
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
            case IconKind.ChevronUp:
                g.DrawLines(pen, new[]
                {
                    new PointF(l + 1, cy + 2f),
                    new PointF(cx, cy - 2.4f),
                    new PointF(l + w - 1, cy + 2f)
                });
                break;
            case IconKind.Bookmark:
                g.DrawRectangle(pen, l + 3, t + 1, w - 7, h - 3);
                g.FillPolygon(fill, new[]
                {
                    new PointF(l + w * 0.42f, t + 1),
                    new PointF(l + w * 0.64f, t + 1),
                    new PointF(l + w * 0.64f, t + h * 0.5f),
                    new PointF(l + w * 0.53f, t + h * 0.36f),
                    new PointF(l + w * 0.42f, t + h * 0.5f)
                });
                break;
            case IconKind.Arrow:
                g.FillPolygon(fill, new[]
                {
                    new PointF(l + 2, t + 1),
                    new PointF(l + 2, t + h * 0.72f),
                    new PointF(l + w * 0.38f, t + h * 0.52f),
                    new PointF(l + w * 0.62f, t + h - 1),
                    new PointF(l + w * 0.78f, t + h * 0.82f),
                    new PointF(l + w * 0.52f, t + h * 0.42f),
                    new PointF(l + w - 1, t + h * 0.42f)
                });
                break;
            case IconKind.Pencil:
                g.DrawLine(pen, l + 2.5f, t + h - 2.5f, l + w - 5f, t + 3.5f);
                g.DrawLine(pen, l + w - 7.2f, t + 2.2f, l + w - 2.2f, t + 7.2f);
                g.DrawLine(pen, l + w - 5.4f, t + 4.2f, l + w - 3.2f, t + 6.4f);
                g.FillPolygon(fill, new[]
                {
                    new PointF(l + 1.4f, t + h - 1.2f),
                    new PointF(l + 4.2f, t + h - 3.6f),
                    new PointF(l + 3.2f, t + h - 0.6f)
                });
                break;
            case IconKind.Hand:
            case IconKind.Move:
                g.DrawLine(pen, cx, t + 1.5f, cx, t + h - 1.5f);
                g.DrawLine(pen, l + 1.5f, cy, l + w - 1.5f, cy);
                g.DrawLines(pen, new[] { new PointF(cx - 3.2f, t + 4.4f), new PointF(cx, t + 1.2f), new PointF(cx + 3.2f, t + 4.4f) });
                g.DrawLines(pen, new[] { new PointF(cx - 3.2f, t + h - 4.4f), new PointF(cx, t + h - 1.2f), new PointF(cx + 3.2f, t + h - 4.4f) });
                g.DrawLines(pen, new[] { new PointF(l + 4.4f, cy - 3.2f), new PointF(l + 1.2f, cy), new PointF(l + 4.4f, cy + 3.2f) });
                g.DrawLines(pen, new[] { new PointF(l + w - 4.4f, cy - 3.2f), new PointF(l + w - 1.2f, cy), new PointF(l + w - 4.4f, cy + 3.2f) });
                break;
            case IconKind.Sliders:
                g.DrawLine(pen, l + 1, t + h * 0.28f, l + w - 1, t + h * 0.28f);
                g.DrawLine(pen, l + 1, cy, l + w - 1, cy);
                g.DrawLine(pen, l + 1, t + h * 0.74f, l + w - 1, t + h * 0.74f);
                g.FillEllipse(fill, l + w * 0.62f, t + h * 0.28f - 2.4f, 4.8f, 4.8f);
                g.FillEllipse(fill, l + w * 0.28f, cy - 2.4f, 4.8f, 4.8f);
                g.FillEllipse(fill, l + w * 0.5f, t + h * 0.74f - 2.4f, 4.8f, 4.8f);
                break;
            case IconKind.Lock:
                g.DrawArc(pen, cx - 4.2f, t + 1.2f, 8.4f, 7.2f, 200, 140);
                g.DrawLine(pen, cx - 4.2f, t + 5.2f, cx - 4.2f, t + 7.4f);
                g.DrawLine(pen, cx + 4.2f, t + 5.2f, cx + 4.2f, t + 7.4f);
                g.DrawRectangle(pen, cx - 5.4f, cy - 0.4f, 10.8f, 7.6f);
                break;
            case IconKind.Unlock:
                g.DrawArc(pen, cx - 7.4f, t + 1.2f, 8.4f, 7.2f, 200, 140);
                g.DrawLine(pen, cx - 7.4f, t + 5.2f, cx - 7.4f, t + 7.2f);
                g.DrawRectangle(pen, cx - 5.2f, cy - 0.4f, 10.8f, 7.6f);
                break;
            case IconKind.Palette:
                g.DrawEllipse(pen, l + 1, t + 1, w - 3, h - 3);
                g.FillEllipse(fill, cx - 1.5f, cy - 1.5f, 3, 3);
                break;
            case IconKind.Sun:
                g.DrawEllipse(pen, cx - 3, cy - 3, 6, 6);
                g.DrawLine(pen, cx, t + 1, cx, t + 3.2f);
                g.DrawLine(pen, cx, t + h - 3.2f, cx, t + h - 1);
                g.DrawLine(pen, l + 1, cy, l + 3.2f, cy);
                g.DrawLine(pen, l + w - 3.2f, cy, l + w - 1, cy);
                break;
            case IconKind.ChevronRight:
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - 2f, t + 1),
                    new PointF(cx + 2.4f, cy),
                    new PointF(cx - 2f, t + h - 1)
                });
                break;
            case IconKind.ChevronLeft:
                g.DrawLines(pen, new[]
                {
                    new PointF(cx + 2f, t + 1),
                    new PointF(cx - 2.4f, cy),
                    new PointF(cx + 2f, t + h - 1)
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
                g.DrawRectangle(pen, l + 1.5f, t + 1.5f, w - 3f, h - 3f);
                g.DrawLines(pen, new[]
                {
                    new PointF(l + w * 0.24f, cy),
                    new PointF(l + w * 0.42f, t + h * 0.68f),
                    new PointF(l + w * 0.76f, t + h * 0.32f)
                });
                break;
            case IconKind.Tick:
                g.DrawLines(pen, new[]
                {
                    new PointF(l + w * 0.16f, cy),
                    new PointF(l + w * 0.40f, t + h * 0.74f),
                    new PointF(l + w * 0.86f, t + h * 0.22f)
                });
                break;
        }
        g.Restore(state);
    }

    public static void DrawCompass(Graphics g, Rectangle bounds)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        var side = Math.Min(bounds.Width, bounds.Height);
        var x = bounds.Left + (bounds.Width - side) / 2f;
        var y = bounds.Top + (bounds.Height - side) / 2f;
        var radius = side * 0.22f;
        using (var plate = Geo.Round(new RectangleF(x, y, side, side), radius))
        using (var fill = new SolidBrush(Color.FromArgb(59, 77, 97)))
            g.FillPath(fill, plate);
        var cx = x + side / 2f;
        var cy = y + side / 2f;
        var ring = side * 0.29f;
        using (var ringPen = new Pen(Color.White, Math.Max(1.4f, side * 0.055f)))
            g.DrawEllipse(ringPen, cx - ring, cy - ring, ring * 2f, ring * 2f);
        var length = side * 0.30f;
        var width = side * 0.075f;
        var ux = 0.7071f;
        var uy = -0.7071f;
        var px = -uy;
        var py = ux;
        var tipN = new PointF(cx + ux * length, cy + uy * length);
        var tipS = new PointF(cx - ux * length, cy - uy * length);
        var sideA = new PointF(cx + px * width, cy + py * width);
        var sideB = new PointF(cx - px * width, cy - py * width);
        using (var coral = new SolidBrush(Color.FromArgb(255, 90, 74)))
            g.FillPolygon(coral, new[] { tipN, sideA, sideB });
        using (var paper = new SolidBrush(Color.White))
            g.FillPolygon(paper, new[] { tipS, sideB, sideA });
        var hub = Math.Max(1.5f, side * 0.045f);
        using (var hubBrush = new SolidBrush(Color.FromArgb(59, 77, 97)))
            g.FillEllipse(hubBrush, cx - hub, cy - hub, hub * 2f, hub * 2f);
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
