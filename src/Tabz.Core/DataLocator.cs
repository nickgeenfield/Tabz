namespace Tabz;

public static class DataLocator
{
    public const string FileName = "tabz-data.json";
    public const string PointerName = "tabz.path";

    public static string DefaultFile(string appDirectory) => Path.Combine(appDirectory, FileName);

    public static string Resolve(string appDirectory)
    {
        var pointer = Path.Combine(appDirectory, PointerName);
        if (File.Exists(pointer))
        {
            var text = File.ReadAllText(pointer).Trim();
            if (!string.IsNullOrWhiteSpace(text))
                return text;
        }
        return DefaultFile(appDirectory);
    }

    public static void WritePointer(string appDirectory, string dataFile)
    {
        Directory.CreateDirectory(appDirectory);
        var pointer = Path.Combine(appDirectory, PointerName);
        var full = Path.GetFullPath(dataFile);
        var fallback = Path.GetFullPath(DefaultFile(appDirectory));
        if (string.Equals(full, fallback, StringComparison.OrdinalIgnoreCase))
        {
            if (File.Exists(pointer)) File.Delete(pointer);
            return;
        }
        AtomicFile.Write(pointer, full + Environment.NewLine);
    }
}
