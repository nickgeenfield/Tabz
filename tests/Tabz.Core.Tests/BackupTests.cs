namespace Tabz.Tests;

public class BackupTests
{
    [Fact]
    public void Snapshot_name_uses_dotted_dates()
    {
        Assert.Equal("2026.12.01 tabz-data.json", DropboxBackup.SnapshotName(new DateTime(2026, 12, 1)));
        Assert.True(DropboxBackup.TryParseSnapshotDate("2026.12.01 tabz-data.json", out var date));
        Assert.Equal(new DateTime(2026, 12, 1), date);
        Assert.False(DropboxBackup.TryParseSnapshotDate("tabz-data.json", out _));
        Assert.False(DropboxBackup.TryParseSnapshotDate("notes.json", out _));
    }

    [Fact]
    public void Dropbox_candidates_prefer_the_D_drive_then_the_user_profile()
    {
        var candidates = DropboxBackup.CandidateRoots(@"C:\Users\Nicholas");
        Assert.Equal(@"D:\Dropbox", candidates[0]);
        Assert.EndsWith("Dropbox", candidates[1]);
        Assert.StartsWith(@"C:\Users\Nicholas", candidates[1]);

        var preferred = DropboxBackup.FirstExisting(candidates, path => path.StartsWith("D:", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(@"D:\Dropbox", preferred);
        var profile = DropboxBackup.FirstExisting(candidates, path => path.Contains("Users", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(profile);
        Assert.EndsWith("Dropbox", profile);
        Assert.EndsWith("Tabz", DropboxBackup.TabzFolder(preferred!));

        var detected = DropboxBackup.DetectBackupFolder();
        if (detected != null) Assert.EndsWith("Tabz", detected);
    }

    [Fact]
    public void Mirror_writes_a_live_copy_and_rolling_dated_snapshots()
    {
        var root = Path.Combine(Path.GetTempPath(), "tabz-backup-" + Guid.NewGuid().ToString("N"));
        var sourceDir = Path.Combine(root, "app");
        var backup = Path.Combine(root, "Dropbox", "Tabz");
        Directory.CreateDirectory(sourceDir);
        try
        {
            var source = Path.Combine(sourceDir, "tabz-data.json");
            File.WriteAllText(source, "{\"title\":\"one\"}");
            File.WriteAllText(Path.Combine(root, "notes.json"), "keep");
            Directory.CreateDirectory(backup);
            File.WriteAllText(Path.Combine(backup, "notes.json"), "keep");
            File.WriteAllText(Path.Combine(backup, "2026.11.28 tabz-data.json"), "old");
            File.WriteAllText(Path.Combine(backup, "2026.11.29 tabz-data.json"), "edge");

            var today = new DateTime(2026, 12, 1);
            var first = DropboxBackup.Mirror(source, backup, today, keepDays: 3);
            Assert.True(first.Success);
            Assert.Equal("{\"title\":\"one\"}", File.ReadAllText(first.MirrorPath!));
            Assert.Equal("2026.12.01 tabz-data.json", Path.GetFileName(first.SnapshotPath));
            Assert.Equal("{\"title\":\"one\"}", File.ReadAllText(first.SnapshotPath!));

            File.WriteAllText(source, "{\"title\":\"two\"}");
            var second = DropboxBackup.Mirror(source, backup, today, keepDays: 3);
            Assert.True(second.Success);
            Assert.Equal("{\"title\":\"two\"}", File.ReadAllText(second.SnapshotPath!));
            Assert.Single(Directory.EnumerateFiles(backup, "2026.12.01 tabz-data.json"));

            var later = DropboxBackup.Mirror(source, backup, today.AddDays(1), keepDays: 30);
            Assert.True(later.Success);
            Assert.True(File.Exists(Path.Combine(backup, "2026.12.01 tabz-data.json")));
            Assert.True(File.Exists(Path.Combine(backup, "2026.12.02 tabz-data.json")));
            Assert.True(File.Exists(Path.Combine(backup, "2026.11.29 tabz-data.json")));
            Assert.False(File.Exists(Path.Combine(backup, "2026.11.28 tabz-data.json")));
            Assert.Equal("keep", File.ReadAllText(Path.Combine(backup, "notes.json")));
            Assert.True(File.Exists(Path.Combine(backup, DropboxBackup.LiveName)));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void Missing_source_does_not_throw()
    {
        var dir = Path.Combine(Path.GetTempPath(), "tabz-miss-" + Guid.NewGuid().ToString("N"));
        try
        {
            var result = DropboxBackup.Mirror(Path.Combine(dir, "missing.json"), Path.Combine(dir, "backup"), DateTime.Now);
            Assert.False(result.Success);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Library_mirrors_on_save_and_a_bad_backup_folder_does_not_block_the_local_file()
    {
        using var temp = new TempLibrary();
        var backup = Path.Combine(temp.Dir, "Dropbox", "Tabz");
        var settings = temp.Lib.Document.Settings.Copy();
        settings.DropboxBackupEnabled = true;
        settings.DropboxBackupFolder = backup;
        temp.Lib.SetSettings(settings);
        var main = temp.Lib.Document.Spaces[0].Id;
        temp.Lib.AddGroup(main, "News");
        temp.Lib.AddBookmark(Sample.Web("Reuters", "https://www.reuters.com"), temp.Lib.Document.Spaces[0].Groups[0].Id, null);

        Assert.Null(temp.Lib.LastSaveError);
        Assert.Null(temp.Lib.LastBackupError);
        var live = File.ReadAllText(Path.Combine(backup, "tabz-data.json"));
        Assert.Contains("Reuters", live);
        var dated = Directory.EnumerateFiles(backup, "* tabz-data.json").Single();
        Assert.Equal(live, File.ReadAllText(dated));
        Assert.Matches(@"\d{4}\.\d{2}\.\d{2} tabz-data\.json$", Path.GetFileName(dated));

        settings.DropboxBackupFolder = "/dev/null/tabz";
        temp.Lib.SetSettings(settings);
        Assert.Null(temp.Lib.LastSaveError);
        Assert.NotNull(temp.Lib.LastBackupError);
        Assert.Contains("Reuters", File.ReadAllText(temp.Lib.DataFilePath));
    }
}
