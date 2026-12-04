namespace Tabz;

public static class UrlUtil
{
    public static bool TryNormalizeWeb(string? input, out string url, out string? error)
    {
        url = (input ?? "").Trim();
        error = null;
        if (url.Length == 0)
        {
            error = "Enter a web address, like https://example.com.";
            return false;
        }

        if (HasScheme(url)
            && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            error = "Only http and https links can be saved as web bookmarks.";
            return false;
        }

        if (!HasScheme(url))
            url = "https://" + url;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(uri.Host)
            || uri.Host.Contains(' '))
        {
            error = "Enter a web address, like https://example.com.";
            return false;
        }

        return true;
    }

    private static bool HasScheme(string value)
    {
        var colon = value.IndexOf(':');
        if (colon <= 0 || colon > 12) return false;
        if (colon == 1 && char.IsLetter(value[0])) return false;
        for (var i = 0; i < colon; i++)
        {
            if (!char.IsLetter(value[i])) return false;
        }
        return true;
    }
}

public static class Mailto
{
    public static string Build(string? to, string? subject, string? body)
    {
        var builder = new System.Text.StringBuilder("mailto:");
        builder.Append((to ?? "").Trim());
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(subject))
            parts.Add("subject=" + Uri.EscapeDataString(subject));
        if (!string.IsNullOrEmpty(body))
            parts.Add("body=" + Uri.EscapeDataString(body));
        if (parts.Count > 0)
        {
            builder.Append('?');
            builder.Append(string.Join("&", parts));
        }
        return builder.ToString();
    }

    public static (string To, string Subject, string Body) Parse(string? href)
    {
        var value = (href ?? "").Trim();
        if (value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
            value = value[7..];

        var query = value.IndexOf('?');
        var to = query >= 0 ? value[..query] : value;
        var subject = "";
        var body = "";
        if (query >= 0)
        {
            foreach (var part in value[(query + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var eq = part.IndexOf('=');
                var key = Uri.UnescapeDataString(eq >= 0 ? part[..eq] : part);
                var decoded = Uri.UnescapeDataString(eq >= 0 ? part[(eq + 1)..] : "");
                if (key.Equals("subject", StringComparison.OrdinalIgnoreCase)) subject = decoded;
                else if (key.Equals("body", StringComparison.OrdinalIgnoreCase)) body = decoded;
            }
        }
        return (Uri.UnescapeDataString(to), subject, body);
    }
}

public static class BookmarkRules
{
    public static string? Validate(Bookmark draft)
    {
        draft.Title = (draft.Title ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (draft.Title.Length == 0) return "Give the bookmark a title.";
        if (draft.Title.Length > 300) draft.Title = draft.Title[..300];

        draft.Highlight = PaletteColors.NormalizeHighlight(draft.Highlight);
        draft.Url ??= "";
        draft.Path ??= "";
        draft.EmailTo ??= "";
        draft.EmailSubject ??= "";
        draft.EmailBody ??= "";

        switch (draft.Kind)
        {
            case BookmarkKind.Web:
                if (!UrlUtil.TryNormalizeWeb(draft.Url, out var url, out var error))
                    return error;
                draft.Url = url.Length > 2000 ? url[..2000] : url;
                break;
            case BookmarkKind.File:
            case BookmarkKind.Folder:
                draft.Path = draft.Path.Trim().Trim('"');
                if (draft.Path.Length == 0) return "Choose a file or folder.";
                if (draft.Path.Length > 1000) draft.Path = draft.Path[..1000];
                break;
            case BookmarkKind.Email:
                draft.EmailTo = draft.EmailTo.Trim();
                draft.EmailSubject = draft.EmailSubject.Trim();
                draft.EmailBody = draft.EmailBody.Replace("\r\n", "\n");
                if (draft.EmailBody.Length > 5000) draft.EmailBody = draft.EmailBody[..5000];
                if (!draft.EmailTo.Contains('@') || draft.EmailTo.StartsWith('@') || draft.EmailTo.EndsWith('@') || draft.EmailTo.Contains(' '))
                    return "Enter an email address.";
                break;
            default:
                return "Choose what kind of shortcut this is.";
        }

        if (string.IsNullOrWhiteSpace(draft.Id))
            draft.Id = Ids.New();
        return null;
    }
}

public static class LaunchTargets
{
    public static string? For(Bookmark bookmark) => bookmark.Kind switch
    {
        BookmarkKind.Web => string.IsNullOrWhiteSpace(bookmark.Url) ? null : bookmark.Url,
        BookmarkKind.File or BookmarkKind.Folder => string.IsNullOrWhiteSpace(bookmark.Path) ? null : bookmark.Path,
        BookmarkKind.Email => string.IsNullOrWhiteSpace(bookmark.EmailTo) ? null : Mailto.Build(bookmark.EmailTo, bookmark.EmailSubject, bookmark.EmailBody),
        _ => null
    };

    public static IReadOnlyList<string> WebLinks(Group group)
    {
        var links = new List<string>();
        Collect(group.Bookmarks, links);
        foreach (var subgroup in group.Subgroups)
            Collect(subgroup.Bookmarks, links);
        return links;
    }

    public static IReadOnlyList<string> WebLinks(Subgroup subgroup)
    {
        var links = new List<string>();
        Collect(subgroup.Bookmarks, links);
        return links;
    }

    public static int OpenAllDelayMilliseconds(bool reducedMotion) => reducedMotion ? 0 : 60;

    public static bool ShowsCopy(Bookmark bookmark, AppearanceSettings appearance) =>
        appearance.ShowCopyButtons || bookmark.ShowCopyButton;

    public static string? EffectiveHighlight(Bookmark bookmark, AppearanceSettings appearance)
    {
        if (string.IsNullOrEmpty(bookmark.Highlight)) return null;
        return appearance.Monochrome ? "neutral" : bookmark.Highlight;
    }

    private static void Collect(IEnumerable<Bookmark> bookmarks, List<string> links)
    {
        foreach (var bookmark in bookmarks)
        {
            if (bookmark.Kind == BookmarkKind.Web && !string.IsNullOrWhiteSpace(bookmark.Url))
                links.Add(bookmark.Url);
        }
    }
}
