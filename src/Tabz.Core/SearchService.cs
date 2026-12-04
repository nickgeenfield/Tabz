namespace Tabz;

public sealed record SearchHit(
    string BookmarkId,
    string Title,
    string Subtitle,
    string SpaceId,
    string SpaceName,
    string GroupId,
    string GroupName,
    string? SubgroupName,
    BookmarkKind Kind,
    string Target);

public static class SearchService
{
    public static IReadOnlyList<SearchHit> Search(TabzDocument document, string? query, string? activeSpaceId, bool allSpaces)
    {
        var terms = Split(query);
        if (terms.Count == 0) return Array.Empty<SearchHit>();

        var spaces = new List<Space>();
        if (allSpaces)
        {
            var active = Catalog.FindSpace(document, activeSpaceId);
            if (active != null) spaces.Add(active);
            foreach (var space in document.Spaces)
            {
                if (active == null || space.Id != active.Id)
                    spaces.Add(space);
            }
        }
        else
        {
            var active = Catalog.FindSpace(document, activeSpaceId);
            if (active != null) spaces.Add(active);
        }

        var hits = new List<SearchHit>();
        foreach (var space in spaces)
        {
            foreach (var group in space.Groups)
            {
                Collect(space, group, null, group.Bookmarks, terms, hits);
                foreach (var subgroup in group.Subgroups)
                    Collect(space, group, subgroup, subgroup.Bookmarks, terms, hits);
            }
        }
        return hits;
    }

    private static void Collect(Space space, Group group, Subgroup? subgroup, List<Bookmark> bookmarks, List<string> terms, List<SearchHit> hits)
    {
        foreach (var bookmark in bookmarks)
        {
            if (!Matches(bookmark, terms)) continue;
            hits.Add(new SearchHit(
                bookmark.Id,
                bookmark.Title,
                Subtitle(bookmark),
                space.Id,
                space.Name,
                group.Id,
                group.Name,
                subgroup?.Name,
                bookmark.Kind,
                LaunchTargets.For(bookmark) ?? ""));
        }
    }

    private static bool Matches(Bookmark bookmark, List<string> terms)
    {
        var haystack = Haystack(bookmark);
        foreach (var term in terms)
        {
            if (haystack.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0)
                return false;
        }
        return true;
    }

    public static string Haystack(Bookmark bookmark)
    {
        var parts = new List<string> { bookmark.Title ?? "" };
        if (bookmark.Kind == BookmarkKind.Web && Uri.TryCreate(bookmark.Url, UriKind.Absolute, out var uri))
        {
            parts.Add(uri.Host);
            var host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
            parts.Add(host);
            parts.Add(uri.AbsolutePath);
            parts.Add(uri.Query);
        }
        else if (!string.IsNullOrWhiteSpace(bookmark.Url))
        {
            parts.Add(bookmark.Url);
        }

        if (!string.IsNullOrWhiteSpace(bookmark.Path))
        {
            parts.Add(bookmark.Path);
            parts.Add(Path.GetFileName(bookmark.Path));
        }
        if (!string.IsNullOrWhiteSpace(bookmark.EmailTo)) parts.Add(bookmark.EmailTo);
        if (!string.IsNullOrWhiteSpace(bookmark.EmailSubject)) parts.Add(bookmark.EmailSubject);
        return string.Join('\n', parts);
    }

    private static string Subtitle(Bookmark bookmark) => bookmark.Kind switch
    {
        BookmarkKind.Web => FaviconStore.HostOf(bookmark.Url) ?? bookmark.Url,
        BookmarkKind.Email => bookmark.EmailTo,
        _ => bookmark.Path
    };

    private static List<string> Split(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<string>();
        return query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();
    }
}
