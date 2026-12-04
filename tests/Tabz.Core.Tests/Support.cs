namespace Tabz.Tests;

public sealed class TempLibrary : IDisposable
{
    public TempLibrary()
    {
        Dir = Path.Combine(Path.GetTempPath(), "tabz-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Dir);
        Lib = Library.Open(Dir);
    }

    public string Dir { get; }
    public Library Lib { get; }

    public void Dispose()
    {
        try { Directory.Delete(Dir, true); }
        catch { /* the test still reports the assertion that failed */ }
    }
}

public static class Sample
{
    public static Bookmark Web(string title, string url, string? highlight = null) => new()
    {
        Title = title,
        Kind = BookmarkKind.Web,
        Url = url,
        Highlight = highlight
    };
}
