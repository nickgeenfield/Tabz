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

