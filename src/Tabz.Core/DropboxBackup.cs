using System.Globalization;

namespace Tabz;

public sealed record BackupResult(bool Success, string? Error, string? MirrorPath, string? SnapshotPath)
{
    public static BackupResult Ok(string mirror, string snapshot) => new(true, null, mirror, snapshot);
    public static BackupResult Fail(string error) => new(false, error, null, null);
}

public static class DropboxBackup
{
    public const int DefaultRetentionDays = 30;
    public const string LiveName = "tabz-data.json";

    public static IReadOnlyList<string> CandidateRoots(string? userProfile)
    {
        var list = new List<string> { @"D:\Dropbox" };
        if (!string.IsNullOrWhiteSpace(userProfile))
            list.Add(Path.Combine(userProfile, "Dropbox"));
        return list;
    }

    public static string? FirstExisting(IEnumerable<string> candidates, Func<string, bool> exists)
    {
        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate) && exists(candidate))
                return candidate;
        }
        return null;
    }

    public static string TabzFolder(string dropboxRoot) => Path.Combine(dropboxRoot, "Tabz");

    public static string? DetectBackupFolder()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var root = FirstExisting(CandidateRoots(profile), Directory.Exists);
        return root == null ? null : TabzFolder(root);
    }

    public static string SnapshotName(DateTime local) => $"{local:yyyy.MM.dd} tabz-data.json";

    public static bool TryParseSnapshotDate(string fileName, out DateTime date)
    {
        date = default;
        const string suffix = " tabz-data.json";
        if (fileName.Length != 10 + suffix.Length) return false;
        if (!fileName.EndsWith(suffix, StringComparison.Ordinal)) return false;
        return DateTime.TryParseExact(
            fileName[..10],
            "yyyy.MM.dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out date);
    }

    public static BackupResult Mirror(string sourceFile, string backupFolder, DateTime localNow, int keepDays = DefaultRetentionDays)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sourceFile) || !File.Exists(sourceFile))
                return BackupResult.Fail("The data file isn't on disk yet.");
            if (string.IsNullOrWhiteSpace(backupFolder))
                return BackupResult.Fail("Choose a Dropbox backup folder.");
            if (keepDays < 1) keepDays = 1;

            Directory.CreateDirectory(backupFolder);
            var live = Path.Combine(backupFolder, LiveName);
            var snapshot = Path.Combine(backupFolder, SnapshotName(localNow));
            CopyAtomic(sourceFile, live);
            CopyAtomic(sourceFile, snapshot);
            Prune(backupFolder, localNow, keepDays);
            return BackupResult.Ok(live, snapshot);
        }
        catch (Exception ex)
        {
            return BackupResult.Fail(ex.Message);
        }
    }

    public static void Prune(string folder, DateTime today, int keepDays)
    {
        if (!Directory.Exists(folder)) return;
        var cutoff = today.Date.AddDays(-(keepDays - 1));
        foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
        {
            var name = Path.GetFileName(file);
            if (!TryParseSnapshotDate(name, out var date)) continue;
            if (date.Date < cutoff)
                File.Delete(file);
        }
    }

    private static void CopyAtomic(string source, string destination)
    {
        AtomicFile.Write(destination, File.ReadAllText(source));
    }
}
