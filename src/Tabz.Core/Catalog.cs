namespace Tabz;

public static class Catalog
{
    public static Space? FindSpace(TabzDocument document, string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return document.Spaces.FirstOrDefault(s => s.Id == id);
    }

    public readonly record struct GroupHit(Space Space, Group Group, int Index);
    public readonly record struct SubgroupHit(Space Space, Group Group, Subgroup Subgroup, int Index);
    public readonly record struct BookmarkHit(Space Space, Group Group, Subgroup? Subgroup, List<Bookmark> List, Bookmark Bookmark, int Index);

    public static GroupHit? FindGroup(TabzDocument document, string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var space in document.Spaces)
        {
            for (var i = 0; i < space.Groups.Count; i++)
            {
                if (space.Groups[i].Id == id)
                    return new GroupHit(space, space.Groups[i], i);
            }
        }
        return null;
    }

    public static SubgroupHit? FindSubgroup(TabzDocument document, string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var space in document.Spaces)
        {
            foreach (var group in space.Groups)
            {
                for (var i = 0; i < group.Subgroups.Count; i++)
                {
                    if (group.Subgroups[i].Id == id)
                        return new SubgroupHit(space, group, group.Subgroups[i], i);
                }
            }
        }
        return null;
    }

    public static BookmarkHit? FindBookmark(TabzDocument document, string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var space in document.Spaces)
        {
            foreach (var group in space.Groups)
            {
                var direct = FindIn(space, group, null, group.Bookmarks, id);
                if (direct != null) return direct;
                foreach (var subgroup in group.Subgroups)
                {
                    var nested = FindIn(space, group, subgroup, subgroup.Bookmarks, id);
                    if (nested != null) return nested;
                }
            }
        }
        return null;
    }

    public static IEnumerable<Bookmark> Enumerate(Group group)
    {
        foreach (var bookmark in group.Bookmarks) yield return bookmark;
        foreach (var subgroup in group.Subgroups)
            foreach (var bookmark in subgroup.Bookmarks) yield return bookmark;
    }

    public static IEnumerable<BookmarkHit> AllBookmarks(TabzDocument document)
    {
        foreach (var space in document.Spaces)
        {
            foreach (var group in space.Groups)
            {
                for (var i = 0; i < group.Bookmarks.Count; i++)
                    yield return new BookmarkHit(space, group, null, group.Bookmarks, group.Bookmarks[i], i);
                foreach (var subgroup in group.Subgroups)
                {
                    for (var i = 0; i < subgroup.Bookmarks.Count; i++)
                        yield return new BookmarkHit(space, group, subgroup, subgroup.Bookmarks, subgroup.Bookmarks[i], i);
                }
            }
        }
    }

    private static BookmarkHit? FindIn(Space space, Group group, Subgroup? subgroup, List<Bookmark> list, string id)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].Id == id)
                return new BookmarkHit(space, group, subgroup, list, list[i], i);
        }
        return null;
    }
}
