using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Tabz.App;

internal static class AppPaths
{
    public static string ExeDirectory()
    {
        var process = Environment.ProcessPath;
        if (!string.IsNullOrEmpty(process))
        {
            var dir = Path.GetDirectoryName(process);
            if (!string.IsNullOrEmpty(dir)) return dir;
        }
        return AppContext.BaseDirectory;
    }
}

internal static class WindowsShell
{
    public static void Open(string target)
    {
        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
    }

    public static void Reveal(string path)
    {
        var args = File.Exists(path) ? "/select,\"" + path + "\"" : "\"" + path + "\"";
        Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true });
    }

    public static void Copy(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Clipboard.SetText(text);
    }
}

internal static class Native
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

    public static void UseDarkTitle(Form form, bool dark)
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            var value = dark ? 1 : 0;
            DwmSetWindowAttribute(form.Handle, 20, ref value, sizeof(int));
        }
        catch
        {
            // Older Windows builds ignore immersive dark mode.
        }
    }

    public static void Cue(TextBox box, string text)
    {
        if (!OperatingSystem.IsWindows()) return;
        const int banner = 0x1501;
        void Apply() => SendMessage(box.Handle, banner, (IntPtr)1, text);
        if (box.IsHandleCreated) Apply();
        else box.HandleCreated += (_, _) => Apply();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetColorizationColor(out uint color, out bool opaque);

    [DllImport("user32.dll")]
    private static extern bool ShowScrollBar(IntPtr hWnd, int bar, bool show);

    public static void HideHorizontalBar(Control control)
    {
        if (!OperatingSystem.IsWindows() || !control.IsHandleCreated) return;
        try { ShowScrollBar(control.Handle, 0, false); }
        catch
        {
            // The bar stays hidden by the layout when the host has no scrollbar API.
        }
    }

    public static bool TryColorization(out uint color)
    {
        color = 0;
        if (!OperatingSystem.IsWindows()) return false;
        try { return DwmGetColorizationColor(out color, out _) == 0; }
        catch { return false; }
    }
}

internal static class LiveAccent
{
    private static readonly List<Control> Watchers = new();
    public static Color Color { get; private set; } = Color.FromArgb(AccentRgb.Fallback.R, AccentRgb.Fallback.G, AccentRgb.Fallback.B);
    private static bool _started;

    public static void Start()
    {
        if (_started) return;
        _started = true;
        Refresh();
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            SystemEvents.UserPreferenceChanged += (_, _) => Refresh();
        }
        catch
        {
            // Accent stays on the last colour we read.
        }
    }

    public static void Watch(Control control)
    {
        if (Watchers.Contains(control)) return;
        Watchers.Add(control);
        control.Disposed += (_, _) => Watchers.Remove(control);
        Start();
    }

    public static void Refresh()
    {
        var next = Read();
        var color = Color.FromArgb(next.R, next.G, next.B);
        if (color.ToArgb() == Color.ToArgb()) return;
        Color = color;
        foreach (var control in Watchers.ToArray())
        {
            if (!control.IsDisposed) control.Invalidate();
        }
    }

    public static AccentRgb Read()
    {
        int? registry = null;
        uint? colorization = null;
        if (OperatingSystem.IsWindows())
        {
            try
            {
                if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "AccentColor", null) is int raw)
                    registry = raw;
            }
            catch
            {
                registry = null;
            }
            try
            {
                if (Native.TryColorization(out var packed))
                    colorization = packed;
            }
            catch
            {
                colorization = null;
            }
        }
        return WindowsAccent.Resolve(registry, colorization);
    }

    public const int ColorizationChanged = 0x0320;
}

internal sealed class FaviconClient : IDisposable
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(6) };
    private readonly SemaphoreSlim _gate = new(4, 4);
    private readonly object _sync = new();
    private readonly Dictionary<string, Image> _images = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _failed = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<(Control Ui, Action<Image?> Ready)>> _waiters = new(StringComparer.OrdinalIgnoreCase);

    public FaviconClient()
    {
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Tabz/1.6");
    }

    public Image? Peek(string? url)
    {
        var host = FaviconStore.HostOf(url);
        if (host == null) return null;
        lock (_sync)
            return _images.TryGetValue(host, out var image) ? image : null;
    }

    public void Request(string? url, string dataFile, Control ui, Action<Image?> ready)
    {
        var host = FaviconStore.HostOf(url);
        if (host == null) return;
        List<(Control Ui, Action<Image?> Ready)>? start = null;
        lock (_sync)
        {
            if (_images.TryGetValue(host, out var cached))
            {
                ready(cached);
                return;
            }
            if (_failed.Contains(host)) return;
            if (!_waiters.TryGetValue(host, out var waiters))
            {
                waiters = new List<(Control, Action<Image?>)>();
                _waiters[host] = waiters;
                start = waiters;
            }
            waiters.Add((ui, ready));
        }
        if (start == null) return;

        var path = FaviconStore.PathFor(dataFile, url);
        _ = Task.Run(async () =>
        {
            Image? image = null;
            try
            {
                await _gate.WaitAsync().ConfigureAwait(false);
                try
                {
                    byte[]? bytes = null;
                    if (path != null && File.Exists(path))
                    {
                        try { bytes = await File.ReadAllBytesAsync(path).ConfigureAwait(false); }
                        catch { bytes = null; }
                    }
                    if (bytes == null || bytes.Length < 16)
                    {
                        bytes = await Download(host).ConfigureAwait(false);
                        if (bytes != null && bytes.Length > 16 && path != null)
                        {
                            try { FaviconStore.WriteBytes(path, bytes); }
                            catch { /* a failed cache write still shows the icon */ }
                        }
                    }
                    image = bytes == null ? null : Decode(bytes);
                }
                finally
                {
                    _gate.Release();
                }
            }
            catch
            {
                image = null;
            }

            List<(Control Ui, Action<Image?> Ready)> pending;
            lock (_sync)
            {
                pending = _waiters.TryGetValue(host, out var list) ? list : new();
                _waiters.Remove(host);
                if (image == null) _failed.Add(host);
                else _images[host] = image;
            }
            foreach (var waiter in pending)
                Post(waiter.Ui, image, waiter.Ready);
        });
    }

    private async Task<byte[]?> Download(string host)
    {
        var addresses = new[]
        {
            "https://www.google.com/s2/favicons?sz=64&domain=" + Uri.EscapeDataString(host),
            "https://icons.duckduckgo.com/ip3/" + Uri.EscapeDataString(host) + ".ico"
        };
        foreach (var address in addresses)
        {
            try
            {
                var bytes = await _http.GetByteArrayAsync(address).ConfigureAwait(false);
                if (bytes.Length > 16) return bytes;
            }
            catch
            {
                // Try the next favicon source.
            }
        }
        return null;
    }

    private static Image? Decode(byte[] bytes)
    {
        try
        {
            using var stream = new MemoryStream(bytes);
            using var image = Image.FromStream(stream);
            return new Bitmap(image);
        }
        catch
        {
            return null;
        }
    }

    private readonly List<(Control Ui, Image? Image, Action<Image?> Ready)> _flush = new();
    private System.Windows.Forms.Timer? _flushTimer;

    private void Post(Control ui, Image? image, Action<Image?> ready)
    {
        try
        {
            if (ui.IsDisposed) return;
            if (ui.InvokeRequired)
            {
                ui.BeginInvoke(() => Post(ui, image, ready));
                return;
            }
            _flush.Add((ui, image, ready));
            _flushTimer ??= new System.Windows.Forms.Timer { Interval = 150 };
            _flushTimer.Tick -= Flush;
            _flushTimer.Tick += Flush;
            if (!_flushTimer.Enabled) _flushTimer.Start();
        }
        catch
        {
            // The surface was disposed while the icon was in flight.
        }
    }

    private void Flush(object? sender, EventArgs e)
    {
        _flushTimer?.Stop();
        var batch = _flush.ToArray();
        _flush.Clear();
        var seen = new HashSet<Control>();
        foreach (var item in batch)
        {
            if (item.Ui.IsDisposed) continue;
            item.Ready(item.Image);
            if (seen.Add(item.Ui)) item.Ui.Invalidate();
        }
    }

    public void Dispose()
    {
        _http.Dispose();
        _gate.Dispose();
        lock (_sync)
        {
            foreach (var image in _images.Values) image.Dispose();
            _images.Clear();
        }
    }
}
