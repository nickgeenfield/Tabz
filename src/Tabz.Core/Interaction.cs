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
public static class SpaceChipMenu
{
    public const bool AnchorToParent = true;
    public static readonly bool RebuildWhileMenuOpen = false;

    public sealed class Session
    {
        public bool MenuShown { get; private set; }
        public bool DisposedDuringShow { get; private set; }
        public string? Error { get; private set; }
        public bool RebuiltAfterClose { get; private set; }
        private bool _open;
        private bool _pending;

        public void Show()
        {
            _open = true;
            MenuShown = true;
            if (RebuildWhileMenuOpen)
            {
                DisposedDuringShow = true;
                Error = "ObjectDisposedException";
            }
        }

        public void RequestRebuild()
        {
            if (_open) _pending = true;
            else RebuiltAfterClose = true;
        }

        public void Close()
        {
            _open = false;
            if (!_pending) return;
            _pending = false;
            RebuiltAfterClose = true;
        }
    }
}

public interface IStartupStore
{
    bool IsRegistered(string name);
    void Register(string name, string command);
    void Unregister(string name);
}

public static class StartupCommands
{
    public const string Name = "Tabz";

    public static string Quote(string path) => "\"" + (path ?? "").Replace("\"", "") + "\"";

    public static void Set(IStartupStore store, string path, bool enabled)
    {
        if (enabled) store.Register(Name, Quote(path));
        else store.Unregister(Name);
    }
}

public sealed class MemoryStartupStore : IStartupStore
{
    private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

    public bool IsRegistered(string name) => _values.ContainsKey(name);

    public void Register(string name, string command) => _values[name] = command;

    public void Unregister(string name) => _values.Remove(name);

    public string? Command(string name) => _values.TryGetValue(name, out var value) ? value : null;
}

public static class ModeChrome
{
    public const string LightTray = "#EDEFF2";
    public const string LightTrayBorder = "#E0E3E8";
    public const string LightActive = "#FFFFFF";
    public const string LightActiveBorder = "#A8AFBA";
    public const string DarkTray = "#2A2D34";
    public const string DarkTrayBorder = "#383C46";
    public const string DarkActive = "#3E434F";
    public const string DarkActiveBorder = "#7A8496";
    public const float InactiveOpacity = 0.68f;
    public const int ShadowAlpha = 18;
    public const float ActiveBorderWidth = 1.5f;
}

public enum DeleteKeyTarget
{
    None,
    FocusedItem,
    Selection
}

public static class DeleteKey
{
    public static DeleteKeyTarget Choose(bool typingInText, int selectedCount, bool hasFocusedItem)
    {
        if (typingInText) return DeleteKeyTarget.None;
        if (selectedCount > 0) return DeleteKeyTarget.Selection;
        if (hasFocusedItem) return DeleteKeyTarget.FocusedItem;
        return DeleteKeyTarget.None;
    }
}

public static class ColourMenu
{
    public static bool IsTicked(string? current, string? option) =>
        string.Equals(current ?? "", option ?? "", StringComparison.OrdinalIgnoreCase);
}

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
