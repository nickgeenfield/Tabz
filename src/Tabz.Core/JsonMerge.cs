namespace Tabz;

public static class JsonMerge
{
    public static void Apply(TabzDocument target, TabzDocument incoming)
    {
        var usedIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var hit in Catalog.AllBookmarks(target))
            usedIds.Add(hit.Bookmark.Id);
        foreach (var space in target.Spaces)
        {
            usedIds.Add(space.Id);
            foreach (var group in space.Groups)
            {
                usedIds.Add(group.Id);
                foreach (var subgroup in group.Subgroups)
                    usedIds.Add(subgroup.Id);
            }
        }

        var consumedSpaces = new HashSet<string>(StringComparer.Ordinal);
        foreach (var space in incoming.Spaces)
        {
            var dest = MatchSpace(target, space);
            if (dest != null && !consumedSpaces.Add(dest.Id))
                dest = null;
            if (dest == null)
            {
                target.Spaces.Add(CopySpace(space, usedIds));
                continue;
            }
            foreach (var group in space.Groups)
                MergeGroup(target, dest, group, usedIds);
        }
    }

    private static Space? MatchSpace(TabzDocument target, Space incoming)
    {
        var byId = target.Spaces.FirstOrDefault(s => s.Id == incoming.Id);
        if (byId != null) return byId;
        if (incoming.IsMain)
            return target.Spaces.FirstOrDefault(s => s.IsMain);
        return target.Spaces.FirstOrDefault(s => s.Name.Equals(incoming.Name, StringComparison.OrdinalIgnoreCase));
    }

    private static void MergeGroup(TabzDocument target, Space dest, Group incoming, HashSet<string> usedIds)
    {
        var group = dest.Groups.FirstOrDefault(g => g.Id == incoming.Id)
            ?? dest.Groups.FirstOrDefault(g => g.Name.Equals(incoming.Name, StringComparison.OrdinalIgnoreCase));
        if (group == null)
        {
            dest.Groups.Add(CopyGroup(incoming, usedIds));
            return;
        }

        foreach (var bookmark in incoming.Bookmarks)
            MergeBookmark(target, group.Bookmarks, bookmark, usedIds);
        foreach (var subgroup in incoming.Subgroups)
        {
            var sub = group.Subgroups.FirstOrDefault(s => s.Id == subgroup.Id)
                ?? group.Subgroups.FirstOrDefault(s => s.Name.Equals(subgroup.Name, StringComparison.OrdinalIgnoreCase));
            if (sub == null)
            {
                group.Subgroups.Add(CopySubgroup(subgroup, usedIds));
                continue;
            }
            var dot = PaletteColors.NormalizeDot(subgroup.DotColor);
            if (dot != "neutral") sub.DotColor = dot;
            foreach (var bookmark in subgroup.Bookmarks)
                MergeBookmark(target, sub.Bookmarks, bookmark, usedIds);
        }
    }

    private static void MergeBookmark(TabzDocument target, List<Bookmark> dest, Bookmark source, HashSet<string> usedIds)
    {
        if (!string.IsNullOrEmpty(source.Id))
        {
            var existing = Catalog.FindBookmark(target, source.Id);
            if (existing != null)
            {
                ApplyHighlight(existing.Value.Bookmark, source);
                return;
            }
        }

        var signature = Signature(source);
        var local = dest.FirstOrDefault(b => Signature(b) == signature);
        if (local != null)
        {
            ApplyHighlight(local, source);
            if (source.ShowCopyButton) local.ShowCopyButton = true;
            return;
        }

        var copy = source.Copy();
        copy.Id = Fresh(copy.Id, usedIds);
        copy.Highlight = PaletteColors.NormalizeHighlight(copy.Highlight);
        dest.Add(copy);
    }

    private static void ApplyHighlight(Bookmark local, Bookmark incoming)
    {
        if (incoming.Highlight == null) return;
        var color = PaletteColors.NormalizeHighlight(incoming.Highlight);
        if (color != null) local.Highlight = color;
    }

    private static Space CopySpace(Space source, HashSet<string> usedIds)
    {
        var copy = new Space
        {
            Id = Fresh(source.Id, usedIds),
            Name = string.IsNullOrWhiteSpace(source.Name) ? "Space" : source.Name,
            IsMain = false,
            Folded = source.Folded
        };
        foreach (var group in source.Groups)
            copy.Groups.Add(CopyGroup(group, usedIds));
        return copy;
    }

    private static Group CopyGroup(Group source, HashSet<string> usedIds)
    {
        var copy = new Group
        {
            Id = Fresh(source.Id, usedIds),
            Name = string.IsNullOrWhiteSpace(source.Name) ? "Group" : source.Name,
            Collapsed = source.Collapsed
        };
        foreach (var bookmark in source.Bookmarks)
            copy.Bookmarks.Add(CopyBookmark(bookmark, usedIds));
        foreach (var subgroup in source.Subgroups)
            copy.Subgroups.Add(CopySubgroup(subgroup, usedIds));
        return copy;
    }

    private static Subgroup CopySubgroup(Subgroup source, HashSet<string> usedIds)
    {
        var copy = new Subgroup
        {
            Id = Fresh(source.Id, usedIds),
            Name = string.IsNullOrWhiteSpace(source.Name) ? "Subgroup" : source.Name,
            DotColor = PaletteColors.NormalizeDot(source.DotColor),
            Collapsed = source.Collapsed
        };
        foreach (var bookmark in source.Bookmarks)
            copy.Bookmarks.Add(CopyBookmark(bookmark, usedIds));
        return copy;
    }

    private static Bookmark CopyBookmark(Bookmark source, HashSet<string> usedIds)
    {
        var copy = source.Copy();
        copy.Id = Fresh(copy.Id, usedIds);
        copy.Highlight = PaletteColors.NormalizeHighlight(copy.Highlight);
        return copy;
    }

    private static string Fresh(string? id, HashSet<string> used)
    {
        if (string.IsNullOrWhiteSpace(id) || !used.Add(id))
        {
            id = Ids.New();
            used.Add(id);
        }
        return id;
    }

    public static string Signature(Bookmark bookmark) => bookmark.Kind switch
    {
        BookmarkKind.Web => "web\n" + bookmark.Url.Trim().ToLowerInvariant(),
        BookmarkKind.Email => "email\n" + bookmark.EmailTo.Trim().ToLowerInvariant(),
        BookmarkKind.Folder => "folder\n" + bookmark.Path.Trim().ToLowerInvariant(),
        _ => "file\n" + bookmark.Path.Trim().ToLowerInvariant()
    };
}
