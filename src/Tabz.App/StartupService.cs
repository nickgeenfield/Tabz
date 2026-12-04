using Microsoft.Win32;

namespace Tabz.App;

internal static class StartupService
{
    public static IStartupStore Store { get; set; } = new WindowsStartupStore();

    public static bool IsEnabled() => Store.IsRegistered(StartupCommands.Name);

    public static void Set(bool enabled)
    {
        var path = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(path))
            path = Path.Combine(AppPaths.ExeDirectory(), "Tabz.exe");
        StartupCommands.Set(Store, path, enabled);
    }
}

internal sealed class WindowsStartupStore : IStartupStore
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public bool IsRegistered(string name)
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
            return key?.GetValue(name) != null;
        }
        catch
        {
            return false;
        }
    }

    public void Register(string name, string command)
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            key?.SetValue(name, command);
        }
        catch
        {
            // A locked registry key leaves the checkbox unchanged on the next open.
        }
    }

    public void Unregister(string name)
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            key?.DeleteValue(name, false);
        }
        catch
        {
            // Same as Register: the next settings open shows the real key.
        }
    }
}
