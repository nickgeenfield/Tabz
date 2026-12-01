namespace Tabz;

public enum WorkMode
{
    View,
    Edit,
    Reorder,
    Bulk
}

/// <summary>
/// View is the resting mode. Edit, reorder, and bulk return to view after one
/// completed action unless the padlock is locked.
/// </summary>
public sealed class WorkSession
{
    public WorkMode Mode { get; private set; } = WorkMode.View;
    public bool Locked { get; private set; }

    public void Select(WorkMode mode) => Mode = mode;

    public void ToggleLock() => Locked = !Locked;

    public void CompleteAction()
    {
        if (!Locked && Mode != WorkMode.View)
            Mode = WorkMode.View;
    }
}

/// <summary>
/// Inline search. Dismiss clears the query and drops focus.
/// </summary>
public sealed class SearchSession
{
    public string Query { get; private set; } = "";
    public bool Focused { get; private set; }

    public bool IsActive => Focused || Query.Length > 0;

    public void Focus() => Focused = true;

    public void Type(string? text)
    {
        Query = text ?? "";
        Focused = true;
    }

    public void Clear() => Query = "";

    public void Dismiss()
    {
        Query = "";
        Focused = false;
    }
}

public static class DragMetrics
{
    public const int Threshold = 6;

    public static bool Passed(int dx, int dy) =>
        Math.Abs(dx) > Threshold || Math.Abs(dy) > Threshold;
}

public static class CornerMetrics
{
    public static int Radius(CornerStyle style, int rounded) =>
        style == CornerStyle.Square ? 0 : rounded;
}

/// <summary>
/// File dialog flags for Internet Shortcuts and shell links.
/// DereferenceLinks must stay false so .url and .lnk files can be chosen.
/// </summary>
public static class FilePickerPolicy
{
    public const bool DereferenceLinks = false;
    public const bool ValidateNames = true;
    public const bool CheckFileExists = true;
}

/// <summary>
/// WinForms raises ContextMenuStrip.Closed before ToolStripMenuItem.Click.
/// Disposing inside Closed makes the click throw ObjectDisposedException.
/// </summary>
public static class MenuSafety
{
    public const bool DisposeOnClosed = false;
}

public sealed class MenuActionSequence
{
    public bool Disposed { get; private set; }
    public bool Clicked { get; private set; }
    public string? Error { get; private set; }

    public void Run(bool disposeOnClosed)
    {
        Disposed = false;
        Clicked = false;
        Error = null;
        if (disposeOnClosed)
            Disposed = true;
        if (Disposed)
        {
            Error = "ObjectDisposedException";
            return;
        }
        Clicked = true;
        Disposed = true;
    }
}
