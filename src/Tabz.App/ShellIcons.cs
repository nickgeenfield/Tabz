using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace Tabz.App;

internal static class BookmarkArt
{
    public static bool TryDrawShell(Graphics g, Rectangle slot, BookmarkKind kind, string? path, int dpi, Control host)
    {
        if (!ShellIconRules.UsesShellIcon(kind) || slot.Width < 2 || slot.Height < 2) return false;
        var pixels = ShellIconRules.DevicePixels(Math.Max(slot.Width, slot.Height), dpi);
        var cache = ShellIconCache.Shared;
        if (!cache.TryPeek(kind, path, pixels, out var image))
        {
            cache.Request(kind, path, pixels, host);
            return false;
        }
        if (image == null) return false;
        var state = g.Save();
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.DrawImage(image, slot);
        g.Restore(state);
        return true;
    }
}

internal sealed class ShellIconCache : IDisposable
{
    public static ShellIconCache Shared { get; } = new();

    private readonly object _gate = new();
    private readonly Dictionary<string, Image?> _images = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<Control>> _waiters = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposed;

    public bool TryPeek(BookmarkKind kind, string? path, int pixels, out Image? image)
    {
        image = null;
        var key = ShellIconRules.CacheKey(kind, path, pixels);
        if (key.Length == 0) return true;
        lock (_gate)
        {
            if (_disposed) return true;
            return _images.TryGetValue(key, out image);
        }
    }

    public void Request(BookmarkKind kind, string? path, int pixels, Control host)
    {
        if (!OperatingSystem.IsWindows() || host.IsDisposed) return;
        var key = ShellIconRules.CacheKey(kind, path, pixels);
        if (key.Length == 0) return;
        lock (_gate)
        {
            if (_disposed || _images.ContainsKey(key)) return;
            if (!_waiters.TryGetValue(key, out var waiters))
            {
                waiters = new List<Control>();
                _waiters[key] = waiters;
                ShellIconPump.Enqueue(new ShellIconJob(
                    key,
                    ShellIconRules.ProbePath(kind, path),
                    ShellIconRules.FileAttributes(kind),
                    ShellIconRules.ImageList(pixels),
                    Finish));
            }
            if (!waiters.Contains(host)) waiters.Add(host);
        }
    }

    private void Finish(string key, Image? image)
    {
        Control[] pending;
        lock (_gate)
        {
            if (_disposed)
            {
                image?.Dispose();
                return;
            }
            _images[key] = image;
            pending = _waiters.TryGetValue(key, out var waiters) ? waiters.ToArray() : Array.Empty<Control>();
            _waiters.Remove(key);
        }
        foreach (var host in pending)
        {
            if (host.IsDisposed) continue;
            try
            {
                if (host.IsHandleCreated)
                    host.BeginInvoke(new Action(() =>
                    {
                        if (!host.IsDisposed) host.Invalidate();
                    }));
            }
            catch (InvalidOperationException)
            {
                // The board closed before the icon arrived.
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var image in _images.Values) image?.Dispose();
            _images.Clear();
            _waiters.Clear();
        }
    }
}

internal readonly record struct ShellIconJob(string Key, string Probe, uint Attributes, int ImageList, Action<string, Image?> Done);

internal static class ShellIconPump
{
    private static readonly BlockingCollection<ShellIconJob> Queue = new();
    private static int _started;

    public static void Enqueue(ShellIconJob job)
    {
        if (Interlocked.CompareExchange(ref _started, 1, 0) == 0)
        {
            var thread = new Thread(Pump)
            {
                IsBackground = true,
                Name = "Tabz shell icons"
            };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }
        Queue.Add(job);
    }

    private static void Pump()
    {
        foreach (var job in Queue.GetConsumingEnumerable())
        {
            Bitmap? image = null;
            try
            {
                image = NativeShell.Load(job.Probe, job.Attributes, job.ImageList);
            }
            catch
            {
                image?.Dispose();
                image = null;
            }
            try
            {
                job.Done(job.Key, image);
            }
            catch
            {
                image?.Dispose();
            }
        }
    }
}

internal static class NativeShell
{
    private const uint IconFlag = 0x100;
    private const uint SmallIcon = 0x1;
    private const uint LargeIcon = 0x0;
    private const uint UseFileAttributes = 0x10;
    private const uint SysIconIndex = 0x4000;
    private static readonly Guid ImageListId = new("46EB5926-582E-4017-9FDF-E8998DAA0950");

    public static Bitmap? Load(string probe, uint attributes, int imageList)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var info = new ShFileInfo();
        var listed = SHGetFileInfo(probe, attributes, ref info, (uint)Marshal.SizeOf<ShFileInfo>(), SysIconIndex | UseFileAttributes);
        if (listed != IntPtr.Zero)
        {
            var iid = ImageListId;
            if (SHGetImageList(imageList, ref iid, out var images) == 0 && images != null)
            {
                try
                {
                    if (images.GetIcon(info.iIcon, 1, out var extracted) == 0 && extracted != IntPtr.Zero)
                    {
                        try { return BitmapFromIcon(extracted); }
                        finally { DestroyIcon(extracted); }
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(images);
                }
            }
        }

        info = new ShFileInfo();
        var flags = IconFlag | UseFileAttributes | (imageList == 1 ? SmallIcon : LargeIcon);
        SHGetFileInfo(probe, attributes, ref info, (uint)Marshal.SizeOf<ShFileInfo>(), flags);
        if (info.hIcon == IntPtr.Zero) return null;
        try { return BitmapFromIcon(info.hIcon); }
        finally { DestroyIcon(info.hIcon); }
    }

    private static Bitmap? BitmapFromIcon(IntPtr handle)
    {
        using var icon = Icon.FromHandle(handle);
        if (icon.Width < 1 || icon.Height < 1) return null;
        var bitmap = new Bitmap(icon.Width, icon.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.Transparent);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawIcon(icon, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
        return bitmap;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string path, uint attributes, ref ShFileInfo info, uint size, uint flags);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetImageList(int imageList, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IImageList? images);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr handle);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileInfo
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ImageListDrawParams
    {
        public int cbSize;
        public IntPtr himl;
        public int i;
        public IntPtr hdcDst;
        public int x;
        public int y;
        public int cx;
        public int cy;
        public int xBitmap;
        public int yBitmap;
        public int rgbBk;
        public int rgbFg;
        public int fStyle;
        public int dwRop;
        public int fState;
        public int Frame;
        public int crEffect;
    }

    [ComImport]
    [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IImageList
    {
        [PreserveSig] int Add(IntPtr image, IntPtr mask, ref int index);
        [PreserveSig] int ReplaceIcon(int index, IntPtr icon, ref int newIndex);
        [PreserveSig] int SetOverlayImage(int image, int overlay);
        [PreserveSig] int Replace(int index, IntPtr image, IntPtr mask);
        [PreserveSig] int AddMasked(IntPtr image, int mask, ref int index);
        [PreserveSig] int Draw(ref ImageListDrawParams parameters);
        [PreserveSig] int Remove(int index);
        [PreserveSig] int GetIcon(int index, int flags, out IntPtr icon);
    }
}
