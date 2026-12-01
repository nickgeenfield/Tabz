namespace Tabz.App;

internal sealed class Palette : IDisposable
{
    private Palette()
    {
    }

    public bool Dark { get; private set; }
    public Color Page { get; private set; }
    public Color Ink { get; private set; }
    public Color Muted { get; private set; }
    public Color Faint { get; private set; }
    public Color Line { get; private set; }
    public Color Pill { get; private set; }
    public Color PillBorder { get; private set; }
    public Color PillHover { get; private set; }
    public Color Card { get; private set; }
    public Color CardBorder { get; private set; }
    public Color Chip { get; private set; }
    public Color ChipText { get; private set; }
    public Color ChipBorder { get; private set; }
    public Color Hover { get; private set; }
    public Color SoftFill { get; private set; }
    public Color Input { get; private set; }
    public Color Toast { get; private set; }
    public Color ToastText { get; private set; }
    public string Family { get; private set; } = "Segoe UI";
    public Font Ui { get; private set; } = null!;
    public Font Strong { get; private set; } = null!;
    public Font Small { get; private set; } = null!;
    public int PillHeight { get; private set; } = 32;
    public int IconSize { get; private set; } = 16;
    public int Radius { get; private set; } = 8;
    public int ColumnWidth { get; private set; } = 228;
    public int Gap { get; private set; } = 28;
    public int Pad { get; private set; } = 28;
    public BackgroundStyle Background { get; private set; }
    public GroupTitleStyle TitleStyle { get; private set; }
    public GroupSurfaceStyle Surface { get; private set; }

    public static bool SystemIsLight()
    {
        if (!OperatingSystem.IsWindows()) return true;
        try
        {
            var value = Microsoft.Win32.Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme",
                1);
            return Convert.ToInt32(value ?? 1) != 0;
        }
        catch
        {
            return true;
        }
    }

    public static Palette Create(AppearanceSettings appearance)
    {
        var light = appearance.Theme switch
        {
            ThemeMode.Light => true,
            ThemeMode.Dark => false,
            _ => SystemIsLight()
        };
        var choice = FontChoices.ById(appearance.FontId);
        var family = ResolveFamily(choice);
        var (text, title, small, pill, icon, radius, column, gap, pad) = appearance.Density switch
        {
            Density.Compact => (9f, 9.5f, 8f, 26, 14, 7, 200, 18, 20),
            Density.Comfortable => (11.5f, 12f, 9.5f, 38, 18, 10, 260, 32, 32),
            _ => (10f, 10.5f, 8.5f, 32, 16, 8, 228, 26, 28)
        };
        radius = CornerMetrics.Radius(appearance.Corners, radius);
        var palette = new Palette
        {
            Dark = !light,
            Family = family,
            Ui = Make(family, text, false),
            Strong = Make(family, title, true),
            Small = Make(family, small, false),
            PillHeight = pill,
            IconSize = icon,
            Radius = radius,
            ColumnWidth = column,
            Gap = gap,
            Pad = pad,
            Background = appearance.Background,
            TitleStyle = appearance.TitleStyle,
            Surface = appearance.Surface
        };
        if (light)
        {
            palette.Page = Color.FromArgb(245, 245, 246);
            palette.Ink = Color.FromArgb(28, 28, 31);
            palette.Muted = Color.FromArgb(110, 110, 115);
            palette.Faint = Color.FromArgb(160, 160, 166);
            palette.Line = Color.FromArgb(228, 228, 231);
            palette.Pill = Color.White;
            palette.PillBorder = Color.FromArgb(228, 228, 231);
            palette.PillHover = Color.FromArgb(236, 236, 239);
            palette.Card = Color.White;
            palette.CardBorder = Color.FromArgb(236, 236, 238);
            palette.Chip = Color.FromArgb(232, 234, 238);
            palette.ChipText = Color.FromArgb(31, 35, 40);
            palette.ChipBorder = Color.FromArgb(207, 212, 220);
            palette.Hover = Color.FromArgb(238, 238, 240);
            palette.SoftFill = Color.FromArgb(232, 233, 236);
            palette.Input = Color.White;
            palette.Toast = Color.FromArgb(232, 234, 238);
            palette.ToastText = Color.FromArgb(31, 35, 40);
        }
        else
        {
            palette.Page = Color.FromArgb(18, 18, 20);
            palette.Ink = Color.FromArgb(242, 242, 244);
            palette.Muted = Color.FromArgb(161, 161, 168);
            palette.Faint = Color.FromArgb(110, 110, 118);
            palette.Line = Color.FromArgb(46, 46, 52);
            palette.Pill = Color.FromArgb(28, 28, 32);
            palette.PillBorder = Color.FromArgb(52, 52, 58);
            palette.PillHover = Color.FromArgb(36, 36, 40);
            palette.Card = Color.FromArgb(26, 26, 30);
            palette.CardBorder = Color.FromArgb(48, 48, 54);
            palette.Chip = Color.FromArgb(54, 58, 68);
            palette.ChipText = Color.FromArgb(236, 238, 242);
            palette.ChipBorder = Color.FromArgb(86, 92, 104);
            palette.Hover = Color.FromArgb(42, 42, 46);
            palette.SoftFill = Color.FromArgb(52, 54, 62);
            palette.Input = Color.FromArgb(28, 28, 32);
            palette.Toast = Color.FromArgb(54, 58, 68);
            palette.ToastText = Color.FromArgb(236, 238, 242);
        }
        return palette;
    }

    public Color Dot(string? name) => (name ?? "").ToLowerInvariant() switch
    {
        "blue" => Color.FromArgb(59, 130, 246),
        "green" => Color.FromArgb(34, 160, 107),
        "amber" => Color.FromArgb(212, 146, 10),
        "rose" => Color.FromArgb(232, 93, 117),
        "purple" => Color.FromArgb(139, 92, 246),
        "red" => Color.FromArgb(220, 76, 86),
        "yellow" => Color.FromArgb(214, 176, 48),
        "orange" => Color.FromArgb(224, 122, 48),
        _ => Dark ? Color.FromArgb(156, 163, 175) : Color.FromArgb(156, 163, 175)
    };

    public (Color Back, Color Border) Tint(string? name)
    {
        var key = (name ?? "").ToLowerInvariant();
        if (Dark)
        {
            return key switch
            {
                "blue" => (Color.FromArgb(26, 40, 56), Color.FromArgb(44, 64, 88)),
                "green" => (Color.FromArgb(21, 40, 31), Color.FromArgb(35, 70, 52)),
                "amber" => (Color.FromArgb(42, 36, 22), Color.FromArgb(67, 60, 34)),
                "rose" => (Color.FromArgb(44, 28, 32), Color.FromArgb(74, 48, 54)),
                "purple" => (Color.FromArgb(36, 28, 50), Color.FromArgb(60, 48, 80)),
                "red" => (Color.FromArgb(48, 28, 30), Color.FromArgb(78, 46, 50)),
                "yellow" => (Color.FromArgb(46, 40, 22), Color.FromArgb(74, 64, 34)),
                "orange" => (Color.FromArgb(48, 34, 22), Color.FromArgb(78, 54, 34)),
                "neutral" => (Color.FromArgb(34, 34, 38), Color.FromArgb(52, 52, 58)),
                _ => (Pill, PillBorder)
            };
        }
        return key switch
        {
            "blue" => (Color.FromArgb(232, 241, 252), Color.FromArgb(212, 228, 246)),
            "green" => (Color.FromArgb(231, 246, 238), Color.FromArgb(211, 238, 223)),
            "amber" => (Color.FromArgb(251, 243, 224), Color.FromArgb(243, 228, 192)),
            "rose" => (Color.FromArgb(253, 236, 238), Color.FromArgb(248, 213, 218)),
            "purple" => (Color.FromArgb(243, 238, 251), Color.FromArgb(228, 217, 245)),
            "red" => (Color.FromArgb(252, 234, 234), Color.FromArgb(244, 210, 210)),
            "yellow" => (Color.FromArgb(252, 246, 220), Color.FromArgb(240, 226, 176)),
            "orange" => (Color.FromArgb(252, 238, 224), Color.FromArgb(242, 214, 186)),
            "neutral" => (Color.FromArgb(243, 243, 245), Color.FromArgb(228, 228, 231)),
            _ => (Pill, PillBorder)
        };
    }

    public static void PaintBackdrop(Graphics g, Rectangle rect, Palette palette)
    {
        using (var brush = new SolidBrush(palette.Page))
            g.FillRectangle(brush, rect);
        if (rect.Width < 2 || rect.Height < 2) return;
        switch (palette.Background)
        {
            case BackgroundStyle.SubtleGradient:
                var bottom = palette.Dark ? Color.FromArgb(14, 14, 16) : Color.FromArgb(236, 236, 238);
                using (var grad = new LinearGradientBrush(rect, palette.Page, bottom, LinearGradientMode.Vertical))
                    g.FillRectangle(grad, rect);
                break;
            case BackgroundStyle.Stripes:
                var stripe = palette.Dark ? Color.FromArgb(16, 255, 255, 255) : Color.FromArgb(14, 0, 0, 0);
                using (var pen = new Pen(stripe))
                {
                    for (var y = rect.Top; y < rect.Bottom; y += 8)
                        g.DrawLine(pen, rect.Left, y, rect.Right, y);
                }
                break;
            case BackgroundStyle.Dots:
                var dot = palette.Dark ? Color.FromArgb(26, 255, 255, 255) : Color.FromArgb(20, 0, 0, 0);
                using (var brush = new SolidBrush(dot))
                {
                    for (var y = rect.Top + 6; y < rect.Bottom; y += 18)
                    {
                        for (var x = rect.Left + 6; x < rect.Right; x += 18)
                            g.FillEllipse(brush, x, y, 1.5f, 1.5f);
                    }
                }
                break;
        }
    }

    public void Dispose()
    {
        Ui.Dispose();
        Strong.Dispose();
        Small.Dispose();
    }

    private static string ResolveFamily(FontChoice choice)
    {
        foreach (var name in choice.Fallbacks)
        {
            try
            {
                using var probe = new Font(name, 10f, FontStyle.Regular, GraphicsUnit.Point);
                if (probe.FontFamily.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
                    || probe.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    return name;
            }
            catch
            {
                // Try the next installed face.
            }
        }
        return SystemFonts.MessageBoxFont?.FontFamily?.Name ?? "Segoe UI";
    }

    private static Font Make(string family, float size, bool strong)
    {
        if (strong && family.Equals("Segoe UI", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var semi = new Font("Segoe UI Semibold", size, FontStyle.Regular, GraphicsUnit.Point);
                if (semi.Name.Contains("Semibold", StringComparison.OrdinalIgnoreCase))
                    return semi;
                semi.Dispose();
            }
            catch
            {
                // Bold Segoe UI is the fallback.
            }
        }
        return new Font(family, size, strong ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
    }
}

internal static class Ui
{
    public static void Prepare(Control control)
    {
        typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(control, true);
    }

    public const TextFormatFlags TextFlags =
        TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.Left | TextFormatFlags.NoPadding;

    public static int Measure(string text, Font font)
    {
        var size = TextRenderer.MeasureText(text, font, new Size(int.MaxValue, 40), TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        return size.Width;
    }
}
