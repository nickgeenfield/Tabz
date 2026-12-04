using System.Runtime.InteropServices;

namespace Tabz.App;

internal sealed class BackdropBuffer : IDisposable
{
    private Bitmap? _bitmap;
    private Image? _source;
    private string? _sourcePath;
    private string _key = "";

    public void Paint(Graphics graphics, Point origin, Size area, Size boardSize, AppearanceSettings appearance, Palette theme)
    {
        if (boardSize.Width < 2 || boardSize.Height < 2 || area.Width < 1 || area.Height < 1) return;
        Ensure(boardSize, appearance, theme);
        if (_bitmap == null) return;
        var sx = Math.Max(0, origin.X);
        var sy = Math.Max(0, origin.Y);
        var dx = sx - origin.X;
        var dy = sy - origin.Y;
        var width = Math.Min(area.Width - dx, _bitmap.Width - sx);
        var height = Math.Min(area.Height - dy, _bitmap.Height - sy);
        if (width < 1 || height < 1) return;
        graphics.DrawImage(_bitmap, new Rectangle(dx, dy, width, height), new Rectangle(sx, sy, width, height), GraphicsUnit.Pixel);
    }

    public void Invalidate() => _key = "";

    public void Dispose()
    {
        _bitmap?.Dispose();
        _source?.Dispose();
        _bitmap = null;
        _source = null;
    }

    private void Ensure(Size size, AppearanceSettings appearance, Palette theme)
    {
        var key = string.Join("|", size.Width, size.Height, appearance.Background, appearance.BackgroundPreset, appearance.GradientPreset,
            appearance.BackgroundImagePath, appearance.ImageFit, theme.Dark, theme.Page.ToArgb());
        if (_bitmap != null && _key == key && _bitmap.Width == size.Width && _bitmap.Height == size.Height) return;
        _bitmap?.Dispose();
        _bitmap = new Bitmap(size.Width, size.Height);
        using var canvas = Graphics.FromImage(_bitmap);
        canvas.SmoothingMode = SmoothingMode.HighQuality;
        Draw(canvas, new Rectangle(0, 0, size.Width, size.Height), appearance, theme);
        _key = key;
    }

    private void Draw(Graphics graphics, Rectangle rect, AppearanceSettings appearance, Palette theme)
    {
        if (!string.IsNullOrWhiteSpace(appearance.BackgroundImagePath))
        {
            var image = Source(appearance.BackgroundImagePath);
            if (image != null)
            {
                DrawImage(graphics, rect, image, appearance.ImageFit);
                return;
            }
        }
        if (Backdrops.TryGradient(appearance.GradientPreset, out var stops) && stops.Length > 0)
        {
            DrawGradient(graphics, rect, stops);
            return;
        }
        if (Backdrops.TryPastel(appearance.BackgroundPreset, out var pastel))
        {
            using var brush = new SolidBrush(Color.FromArgb(pastel.R, pastel.G, pastel.B));
            graphics.FillRectangle(brush, rect);
            return;
        }
        Palette.PaintBackdrop(graphics, rect, theme);
    }

    private Image? Source(string path)
    {
        if (_source != null && string.Equals(_sourcePath, path, StringComparison.OrdinalIgnoreCase)) return _source;
        _source?.Dispose();
        _source = null;
        _sourcePath = path;
        try
        {
            if (File.Exists(path))
            {
                using var stream = File.OpenRead(path);
                using var loaded = Image.FromStream(stream);
                _source = new Bitmap(loaded);
            }
        }
        catch
        {
            _source = null;
        }
        return _source;
    }

    private static void DrawImage(Graphics graphics, Rectangle rect, Image image, ImageFit fit)
    {
        if (fit == ImageFit.Tile)
        {
            using var brush = new TextureBrush(image);
            graphics.FillRectangle(brush, rect);
            return;
        }
        if (fit == ImageFit.Fill)
        {
            graphics.DrawImage(image, rect);
            return;
        }
        if (fit == ImageFit.Center)
        {
            using var wash = new SolidBrush(Color.FromArgb(247, 247, 248));
            graphics.FillRectangle(wash, rect);
            var scale = Math.Min(rect.Width / (float)image.Width, rect.Height / (float)image.Height);
            var width = image.Width * scale;
            var height = image.Height * scale;
            graphics.DrawImage(image, rect.X + (rect.Width - width) / 2f, rect.Y + (rect.Height - height) / 2f, width, height);
            return;
        }
        var cover = Math.Max(rect.Width / (float)image.Width, rect.Height / (float)image.Height);
        var cw = image.Width * cover;
        var ch = image.Height * cover;
        graphics.DrawImage(image, rect.X + (rect.Width - cw) / 2f, rect.Y + (rect.Height - ch) / 2f, cw, ch);
    }

    private static void DrawGradient(Graphics graphics, Rectangle rect, Rgb[] stops)
    {
        if (stops.Length == 1)
        {
            using var brush = new SolidBrush(ToColor(stops[0]));
            graphics.FillRectangle(brush, rect);
            return;
        }
        using var gradient = new LinearGradientBrush(rect, ToColor(stops[0]), ToColor(stops[^1]), LinearGradientMode.ForwardDiagonal);
        if (stops.Length > 2)
        {
            var blend = new ColorBlend(stops.Length);
            for (var i = 0; i < stops.Length; i++)
            {
                blend.Colors[i] = ToColor(stops[i]);
                blend.Positions[i] = i / (float)(stops.Length - 1);
            }
            gradient.InterpolationColors = blend;
        }
        graphics.FillRectangle(gradient, rect);
    }

    private static Color ToColor(Rgb color) => Color.FromArgb(color.R, color.G, color.B);
}

internal static class Surface
{
    public static void Paint(Graphics graphics, Control control)
    {
        var board = FindBoard(control);
        if (board == null || !control.IsHandleCreated || !board.IsHandleCreated)
        {
            graphics.Clear(Color.FromArgb(245, 245, 246));
            return;
        }
        if (board.Mode == null) { graphics.Clear(Color.FromArgb(245, 245, 246)); return; }
        var origin = board.PointToClient(control.PointToScreen(Point.Empty));
        board.Buffer.Paint(graphics, origin, control.ClientSize, board.ClientSize, board.Mode.Desk.Appearance, board.Mode.Desk.Theme);
    }

    public static BoardView? FindBoard(Control? control)
    {
        while (control != null)
        {
            if (control is BoardView board) return board;
            control = control.Parent;
        }
        return null;
    }
}

internal static class Redraw
{
    private const int WM_SETREDRAW = 0x000B;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public static void Suspend(Control control)
    {
        if (control.IsHandleCreated)
            SendMessage(control.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
    }

    public static void Resume(Control control)
    {
        if (!control.IsHandleCreated) return;
        SendMessage(control.Handle, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
        control.Invalidate(true);
    }
}

internal static class AppIcons
{
    private static Icon? _icon;
    private static Image? _logo;
    private static Stream? _logoStream;

    public static Icon Icon => _icon ??= Load();
    public static Image? Logo => _logo ??= LoadLogo();

    public static void Apply(Form form) => form.Icon = Icon;

    private static Icon Load()
    {
        var stream = typeof(AppIcons).Assembly.GetManifestResourceStream("Tabz.App.Assets.tabz.ico");
        if (stream != null) return new Icon(stream);
        return SystemIcons.Application;
    }

    private static Image? LoadLogo()
    {
        _logoStream = typeof(AppIcons).Assembly.GetManifestResourceStream("Tabz.App.Assets.tabz.png");
        return _logoStream == null ? null : Image.FromStream(_logoStream);
    }
}

internal static class BackgroundActions
{
    public static void ShowMenu(Control owner, Point point, IDesk desk)
    {
        var menu = CalmMenu.Create(desk.Theme);
        var pastels = new ToolStripMenuItem("Pastel colours");
        foreach (var pastel in Backdrops.Pastels)
        {
            var id = pastel.Id;
            pastels.DropDownItems.Add(CalmMenu.Item(pastel.Label, () => desk.SetPastel(id)));
        }
        var gradients = new ToolStripMenuItem("Gradients");
        foreach (var gradient in Backdrops.Gradients)
        {
            var id = gradient.Id;
            gradients.DropDownItems.Add(CalmMenu.Item(gradient.Label, () => desk.SetGradient(id)));
        }
        var patterns = new ToolStripMenuItem("Patterns");
        patterns.DropDownItems.Add(CalmMenu.Item("Solid", () => desk.SetPattern(BackgroundStyle.Solid)));
        patterns.DropDownItems.Add(CalmMenu.Item("Subtle gradient", () => desk.SetPattern(BackgroundStyle.SubtleGradient)));
        patterns.DropDownItems.Add(CalmMenu.Item("Stripes", () => desk.SetPattern(BackgroundStyle.Stripes)));
        patterns.DropDownItems.Add(CalmMenu.Item("Dots", () => desk.SetPattern(BackgroundStyle.Dots)));
        var fit = new ToolStripMenuItem("Image fit");
        fit.DropDownItems.Add(CalmMenu.Item("Cover", () => desk.SetImageFit(ImageFit.Cover)));
        fit.DropDownItems.Add(CalmMenu.Item("Fill", () => desk.SetImageFit(ImageFit.Fill)));
        fit.DropDownItems.Add(CalmMenu.Item("Center", () => desk.SetImageFit(ImageFit.Center)));
        fit.DropDownItems.Add(CalmMenu.Item("Tile", () => desk.SetImageFit(ImageFit.Tile)));
        menu.Items.Add(pastels);
        menu.Items.Add(gradients);
        menu.Items.Add(patterns);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(CalmMenu.Item("Pick background image…", () => desk.PickBackgroundImage()));
        menu.Items.Add(fit);
        menu.Items.Add(CalmMenu.Item("Clear background image", () => desk.ClearBackgroundImage()));
        menu.Items.Add(new ToolStripSeparator());
        var flow = new ToolStripMenuItem("Flow") { Checked = desk.SpaceFlows() };
        flow.Click += (_, _) => desk.ToggleSpaceFlow();
        menu.Items.Add(flow);
        menu.Items.Add(CalmMenu.Item("New group", () => desk.NewGroup()));
        menu.Items.Add(CalmMenu.Item("New space", () => desk.NewSpace()));
        menu.Items.Add(CalmMenu.Item("Styling", () => desk.OpenStyling()));
        menu.Show(owner, point);
    }
}
