namespace Tabz;

public static class FaviconStore
{
    public static string FolderFor(string dataFilePath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(dataFilePath));
        if (string.IsNullOrEmpty(dir)) dir = Directory.GetCurrentDirectory();
        return Path.Combine(dir, "favicons");
    }

    public static string? HostOf(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return null;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return null;
        if (string.IsNullOrWhiteSpace(uri.Host)) return null;
        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.")) host = host[4..];
        return host.Length == 0 ? null : host;
    }

    public static string FileNameForHost(string host)
    {
        var cleaned = host.Trim().ToLowerInvariant();
        if (cleaned.StartsWith("www.")) cleaned = cleaned[4..];
        foreach (var invalid in Path.GetInvalidFileNameChars())
            cleaned = cleaned.Replace(invalid, '_');
        cleaned = cleaned.Replace(':', '_').Replace('/', '_').Replace('\\', '_');
        if (cleaned.Length == 0) cleaned = "unknown";
        if (cleaned.Length > 80) cleaned = cleaned[..80];
        return cleaned + ".png";
    }

    public static string? PathFor(string dataFilePath, string? url)
    {
        var host = HostOf(url);
        if (host == null) return null;
        return Path.Combine(FolderFor(dataFilePath), FileNameForHost(host));
    }

    public static void WriteBytes(string filePath, byte[] bytes)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var tmp = filePath + ".tmp";
        File.WriteAllBytes(tmp, bytes);
        if (File.Exists(filePath))
        {
            try
            {
                File.Replace(tmp, filePath, null, true);
            }
            catch (Exception ex) when (ex is PlatformNotSupportedException or IOException)
            {
                File.Copy(tmp, filePath, true);
                File.Delete(tmp);
            }
        }
        else
        {
            File.Move(tmp, filePath);
        }
    }
}
