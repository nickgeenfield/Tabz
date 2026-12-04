namespace Tabz;

public static class Bulk
{
    public static int Highlight(TabzDocument document, IEnumerable<string> bookmarkIds, IEnumerable<string> groupIds, string? color)
    {
        color = PaletteColors.NormalizeHighlight(color);
        var bookmarks = bookmarkIds.ToHashSet(StringComparer.Ordinal);
        var groups = groupIds.ToHashSet(StringComparer.Ordinal);
        var changed = 0;
        foreach (var space in document.Spaces)
        {
            foreach (var group in space.Groups)
            {
                var whole = groups.Contains(group.Id);
                foreach (var bookmark in Catalog.Enumerate(group))
                {
                    if (!whole && !bookmarks.Contains(bookmark.Id)) continue;
                    if (bookmark.Highlight == color) continue;
                    bookmark.Highlight = color;
                    changed++;
                }
            }
        }
        return changed;
    }

    public static (int Bookmarks, int Groups) Delete(TabzDocument document, IEnumerable<string> bookmarkIds, IEnumerable<string> groupIds)
    {
        var groups = groupIds.ToHashSet(StringComparer.Ordinal);
        var bookmarks = bookmarkIds.ToHashSet(StringComparer.Ordinal);
        var removedGroups = 0;
        foreach (var space in document.Spaces)
        {
            for (var i = space.Groups.Count - 1; i >= 0; i--)
            {
                var group = space.Groups[i];
                if (!groups.Contains(group.Id)) continue;
                foreach (var bookmark in Catalog.Enumerate(group))
                    bookmarks.Remove(bookmark.Id);
                space.Groups.RemoveAt(i);
                removedGroups++;
            }
        }

        var removedBookmarks = 0;
        foreach (var space in document.Spaces)
        {
            foreach (var group in space.Groups)
            {
                removedBookmarks += group.Bookmarks.RemoveAll(b => bookmarks.Contains(b.Id));
                foreach (var subgroup in group.Subgroups)
                    removedBookmarks += subgroup.Bookmarks.RemoveAll(b => bookmarks.Contains(b.Id));
            }
        }
        return (removedBookmarks, removedGroups);
    }

    public static int MoveBookmarks(TabzDocument document, IEnumerable<string> bookmarkIds, IEnumerable<string> groupIds, string destGroupId, string? destSubgroupId)
    {
        var destGroup = Catalog.FindGroup(document, destGroupId);
        if (destGroup == null) return 0;
        List<Bookmark> dest;
        if (string.IsNullOrEmpty(destSubgroupId))
        {
            dest = destGroup.Value.Group.Bookmarks;
        }
        else
        {
            var subgroup = destGroup.Value.Group.Subgroups.FirstOrDefault(s => s.Id == destSubgroupId);
            if (subgroup == null) return 0;
            dest = subgroup.Bookmarks;
        }

        var ids = bookmarkIds.ToHashSet(StringComparer.Ordinal);
        foreach (var groupId in groupIds)
        {
            var group = Catalog.FindGroup(document, groupId);
            if (group == null) continue;
            foreach (var bookmark in Catalog.Enumerate(group.Value.Group))
                ids.Add(bookmark.Id);
        }
        if (ids.Count == 0) return 0;

        var taken = new List<Bookmark>();
        foreach (var space in document.Spaces)
        {
            foreach (var group in space.Groups)
            {
                Take(group.Bookmarks);
                foreach (var subgroup in group.Subgroups)
                    Take(subgroup.Bookmarks);
            }
        }

        dest.AddRange(taken);
        return taken.Count;

        void Take(List<Bookmark> list)
        {
            for (var i = 0; i < list.Count;)
            {
                if (ids.Contains(list[i].Id))
                {
                    taken.Add(list[i]);
                    list.RemoveAt(i);
                }
                else i++;
            }
        }
    }

    public static int MoveGroups(TabzDocument document, IEnumerable<string> groupIds, string destSpaceId)
    {
        var dest = Catalog.FindSpace(document, destSpaceId);
        if (dest == null) return 0;
        var ids = groupIds.ToHashSet(StringComparer.Ordinal);
        if (ids.Count == 0) return 0;
        var taken = new List<Group>();
        foreach (var space in document.Spaces)
        {
            for (var i = 0; i < space.Groups.Count;)
            {
                if (ids.Contains(space.Groups[i].Id))
                {
                    taken.Add(space.Groups[i]);
                    space.Groups.RemoveAt(i);
                }
                else i++;
            }
        }
        dest.Groups.AddRange(taken);
        return taken.Count;
    }
}
