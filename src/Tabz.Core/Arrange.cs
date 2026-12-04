namespace Tabz;

public static class Arrange
{
    public readonly record struct Container(Group Group, Subgroup? Subgroup, List<Bookmark> List);

    public static bool MoveWithin<T>(IList<T> list, int from, int to)
    {
        if (from < 0 || from >= list.Count || to < 0 || to >= list.Count || from == to)
            return false;
        var item = list[from];
        list.RemoveAt(from);
        list.Insert(to, item);
        return true;
    }

    public static bool MoveSpace(TabzDocument document, string spaceId, int dropIndex)
    {
        var from = document.Spaces.FindIndex(s => s.Id == spaceId);
        if (from < 0) return false;
        if (dropIndex == from || dropIndex == from + 1) return false;
        if (dropIndex > from) dropIndex--;
        if (dropIndex < 0) dropIndex = 0;
        if (dropIndex >= document.Spaces.Count) dropIndex = document.Spaces.Count - 1;
        return MoveWithin(document.Spaces, from, dropIndex);
    }

    public static bool NudgeSpace(TabzDocument document, string spaceId, int delta)
    {
        var index = document.Spaces.FindIndex(s => s.Id == spaceId);
        if (index < 0 || delta == 0) return false;
        return MoveWithin(document.Spaces, index, index + Math.Sign(delta));
    }

    public static bool NudgeGroup(TabzDocument document, string groupId, int delta)
    {
        var hit = Catalog.FindGroup(document, groupId);
        if (hit == null || delta == 0) return false;
        return MoveWithin(hit.Value.Space.Groups, hit.Value.Index, hit.Value.Index + Math.Sign(delta));
    }

    public static bool NudgeSubgroup(TabzDocument document, string subgroupId, int delta)
    {
        var hit = Catalog.FindSubgroup(document, subgroupId);
        if (hit == null || delta == 0) return false;
        return MoveWithin(hit.Value.Group.Subgroups, hit.Value.Index, hit.Value.Index + Math.Sign(delta));
    }

    public static bool NudgeBookmark(TabzDocument document, string bookmarkId, int delta)
    {
        var hit = Catalog.FindBookmark(document, bookmarkId);
        if (hit == null || delta == 0) return false;
        return MoveWithin(hit.Value.List, hit.Value.Index, hit.Value.Index + Math.Sign(delta));
    }

    public static bool MoveBookmark(TabzDocument document, string bookmarkId, string destGroupId, string? destSubgroupId, int dropIndex)
    {
        var hit = Catalog.FindBookmark(document, bookmarkId);
        var destGroup = Catalog.FindGroup(document, destGroupId);
        if (hit == null || destGroup == null) return false;

        List<Bookmark> dest;
        if (string.IsNullOrEmpty(destSubgroupId))
        {
            dest = destGroup.Value.Group.Bookmarks;
        }
        else
        {
            var subgroup = destGroup.Value.Group.Subgroups.FirstOrDefault(s => s.Id == destSubgroupId);
            if (subgroup == null) return false;
            dest = subgroup.Bookmarks;
        }

        var item = hit.Value.Bookmark;
        var same = ReferenceEquals(hit.Value.List, dest);
        if (same)
        {
            if (dropIndex == hit.Value.Index || dropIndex == hit.Value.Index + 1) return false;
            if (dropIndex > hit.Value.Index) dropIndex--;
            if (dropIndex < 0) dropIndex = 0;
            if (dropIndex >= dest.Count) dropIndex = dest.Count - 1;
            if (dropIndex == hit.Value.Index) return false;
            dest.RemoveAt(hit.Value.Index);
            dest.Insert(dropIndex, item);
            return true;
        }

        hit.Value.List.RemoveAt(hit.Value.Index);
        if (dropIndex < 0 || dropIndex > dest.Count) dropIndex = dest.Count;
        dest.Insert(dropIndex, item);
        return true;
    }

    public static bool MoveBookmarkAcross(TabzDocument document, string bookmarkId, int direction)
    {
        if (direction == 0) return false;
        var hit = Catalog.FindBookmark(document, bookmarkId);
        if (hit == null) return false;
        var containers = Containers(hit.Value.Space);
        var current = containers.FindIndex(c => ReferenceEquals(c.List, hit.Value.List));
        if (current < 0) return false;
        var next = current + Math.Sign(direction);
        if (next < 0 || next >= containers.Count) return false;
        var item = hit.Value.Bookmark;
        hit.Value.List.RemoveAt(hit.Value.Index);
        containers[next].List.Add(item);
        return true;
    }

    public static List<Container> Containers(Space space)
    {
        var list = new List<Container>();
        foreach (var group in space.Groups)
        {
            list.Add(new Container(group, null, group.Bookmarks));
            foreach (var subgroup in group.Subgroups)
                list.Add(new Container(group, subgroup, subgroup.Bookmarks));
        }
        return list;
    }

    public static bool MoveGroup(TabzDocument document, string groupId, string destSpaceId, int dropIndex)
    {
        var hit = Catalog.FindGroup(document, groupId);
        var dest = Catalog.FindSpace(document, destSpaceId);
        if (hit == null || dest == null) return false;
        if (hit.Value.Space.Id == dest.Id)
        {
            var list = dest.Groups;
            if (dropIndex == hit.Value.Index || dropIndex == hit.Value.Index + 1) return false;
            if (dropIndex > hit.Value.Index) dropIndex--;
            if (dropIndex < 0) dropIndex = 0;
            if (dropIndex >= list.Count) dropIndex = list.Count - 1;
            if (dropIndex == hit.Value.Index) return false;
            var group = hit.Value.Group;
            list.RemoveAt(hit.Value.Index);
            list.Insert(dropIndex, group);
            return true;
        }

        var moving = hit.Value.Group;
        hit.Value.Space.Groups.RemoveAt(hit.Value.Index);
        if (dropIndex < 0 || dropIndex > dest.Groups.Count) dropIndex = dest.Groups.Count;
        dest.Groups.Insert(dropIndex, moving);
        return true;
    }

    public static bool MoveSubgroup(TabzDocument document, string subgroupId, int dropIndex)
    {
        var hit = Catalog.FindSubgroup(document, subgroupId);
        if (hit == null) return false;
        var list = hit.Value.Group.Subgroups;
        if (dropIndex == hit.Value.Index || dropIndex == hit.Value.Index + 1) return false;
        if (dropIndex > hit.Value.Index) dropIndex--;
        if (dropIndex < 0) dropIndex = 0;
        if (dropIndex >= list.Count) dropIndex = list.Count - 1;
        if (dropIndex == hit.Value.Index) return false;
        var subgroup = hit.Value.Subgroup;
        list.RemoveAt(hit.Value.Index);
        list.Insert(dropIndex, subgroup);
        return true;
    }

    public static bool MoveSubgroupTo(TabzDocument document, string subgroupId, string destGroupId)
    {
        var hit = Catalog.FindSubgroup(document, subgroupId);
        var dest = Catalog.FindGroup(document, destGroupId);
        if (hit == null || dest == null) return false;
        if (hit.Value.Group.Id == dest.Value.Group.Id) return false;
        var moving = hit.Value.Subgroup;
        hit.Value.Group.Subgroups.RemoveAt(hit.Value.Index);
        dest.Value.Group.Subgroups.Add(moving);
        return true;
    }

    public static void SetFolded(Space space, bool folded) =>
        space.Folded = folded && space.Groups.Count > 0;
}
