using System.Text;

namespace Tabz;

public static class AtomicFile
{
    public static void Write(string path, string contents)
    {
        var tmp = Begin(path, contents);
        Commit(path, tmp);
    }

    public static string Begin(string path, string contents)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var tmp = path + ".tmp";
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(contents);
        using (var stream = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }

        return tmp;
    }

    public static void Commit(string path, string tmp)
    {
        if (!File.Exists(path))
        {
            File.Move(tmp, path);
            return;
        }

        try
        {
            File.Replace(tmp, path, destinationBackupFileName: null, ignoreMetadataErrors: true);
        }
        catch (Exception ex) when (ex is PlatformNotSupportedException or IOException)
        {
            File.Copy(tmp, path, overwrite: true);
            File.Delete(tmp);
        }
    }
}
