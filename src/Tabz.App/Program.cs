namespace Tabz.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, args) =>
        {
            try { MessageBox.Show(args.Exception.Message, "Tabz"); }
            catch { /* the process is already failing */ }
        };
        var library = Library.Open(AppPaths.ExeDirectory());
        Application.Run(new MainForm(library));
    }
}

internal static class AppIcon
{
    public static Icon Create()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var plate = Geo.Round(new RectangleF(1, 1, 30, 30), 8);
            using var ink = new SolidBrush(Color.FromArgb(17, 17, 17));
            using var paper = new SolidBrush(Color.White);
            g.FillPath(ink, plate);
            g.FillPolygon(paper, new[]
            {
                new PointF(11, 7), new PointF(21, 7), new PointF(21, 25), new PointF(16, 21), new PointF(11, 25)
            });
        }
        return Icon.FromHandle(bitmap.GetHicon());
    }
}
