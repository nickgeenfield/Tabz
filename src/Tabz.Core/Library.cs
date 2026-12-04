using System.Text.Json;

namespace Tabz;

public sealed class Library
{
    private readonly History _history = new();

    private Library(string appDirectory, string dataFilePath, TabzDocument document)
    {
        AppDirectory = appDirectory;
        DataFilePath = dataFilePath;
        Document = document;
    }

    public string AppDirectory { get; }
    public string DataFilePath { get; private set; }
    public TabzDocument Document { get; private set; }
    public string? LastSaveError { get; private set; }
    public string? LastBackupError { get; private set; }
    public string? LastActionLabel { get; private set; }
    public string? RecoveredFrom { get; private set; }
    public bool CanUndo => _history.CanUndo;
    public bool CanRedo => _history.CanRedo;
    public string? UndoLabel => _history.UndoLabel;
    public string? RedoLabel => _history.RedoLabel;
    public string FaviconDirectory => FaviconStore.FolderFor(DataFilePath);
    public event Action? Changed;

    public static Library Open(string appDirectory)
    {
        Directory.CreateDirectory(appDirectory);
        var dataPath = DataLocator.Resolve(appDirectory);
        if (File.Exists(dataPath))
        {
            try
            {
                var raw = File.ReadAllText(dataPath);
                var parsed = DocumentJson.Parse(raw);
                var migrating = parsed.Version < DocumentJson.CurrentVersion;
                if (migrating)
                    UpgradeBackup.SaveOriginal(dataPath, raw, DateTime.Now);
                DocumentJson.EnsureInvariants(parsed);
                var opened = new Library(appDirectory, dataPath, parsed);
                if (migrating) opened.Persist();
                return opened;
            }
            catch (Exception)
            {
                var quarantined = Quarantine(dataPath);
                var fresh = TabzDocument.CreateNew();
                var recovered = new Library(appDirectory, dataPath, fresh) { RecoveredFrom = quarantined };
                recovered.Persist();
                return recovered;
            }
        }

        var created = TabzDocument.CreateNew();
        var library = new Library(appDirectory, dataPath, created);
        library.Persist();
        return library;
    }

    public OpResult AddSpace(string name)
    {
        name = CleanName(name);
        if (name.Length == 0) return OpResult.Fail("Give the space a name.");
        Change("Added " + name, () =>
        {
            var space = new Space { Id = Ids.New(), Name = name, OwnBackground = false };
            Document.Spaces.Add(space);
            Document.ActiveSpaceId = space.Id;
        });
        return OpResult.Done();
    }

    public OpResult RenameSpace(string id, string name)
    {
        name = CleanName(name);
        if (name.Length == 0) return OpResult.Fail("Give the space a name.");
        if (Catalog.FindSpace(Document, id) == null) return OpResult.Fail("That space is no longer there.");
        Change("Renamed space", () => Catalog.FindSpace(Document, id)!.Name = name);
        return OpResult.Done();
    }

    public OpResult DeleteSpace(string id)
    {
        var space = Catalog.FindSpace(Document, id);
        if (space == null) return OpResult.Fail("That space is no longer there.");
        if (space.IsMain) return OpResult.Fail("Main stays. It can't be deleted.");
        var name = space.Name;
        Change("Deleted " + name, () =>
        {
            Document.Spaces.RemoveAll(s => s.Id == id);
            if (Document.ActiveSpaceId == id)
                Document.ActiveSpaceId = Document.Spaces.First(s => s.IsMain).Id;
        });
        return OpResult.Done();
    }

    public void SetActiveSpace(string id)
    {
        if (Catalog.FindSpace(Document, id) == null || Document.ActiveSpaceId == id) return;
        Document.ActiveSpaceId = id;
        Touch();
    }

    public OpResult MoveSpace(string id, int index)
    {
        if (Catalog.FindSpace(Document, id) == null) return OpResult.Fail("That space is no longer there.");
        Change("Reordered spaces", () => Arrange.MoveSpace(Document, id, index));
        return OpResult.Done();
    }

    public OpResult NudgeSpace(string id, int delta)
    {
        var index = Document.Spaces.FindIndex(s => s.Id == id);
        var to = index + Math.Sign(delta);
        if (index < 0) return OpResult.Fail("That space is no longer there.");
        if (delta == 0 || to < 0 || to >= Document.Spaces.Count) return OpResult.Nope();
        Change("Reordered spaces", () => Arrange.NudgeSpace(Document, id, delta));
        return OpResult.Done();
    }

    public OpResult AddGroup(string spaceId, string name, string? subgroupName = null, string? dotColor = null, string? groupColor = null)
    {
        name = CleanName(name);
        if (name.Length == 0) return OpResult.Fail("Give the group a name.");
        if (Catalog.FindSpace(Document, spaceId) == null) return OpResult.Fail("Choose a space first.");
        var sub = CleanName(subgroupName ?? "");
        var color = string.IsNullOrWhiteSpace(groupColor) ? "" : PaletteColors.NormalizeDot(groupColor);
        Change("Added " + name, () =>
        {
            var group = new Group { Id = Ids.New(), Name = name, Color = color };
            if (sub.Length > 0)
            {
                group.Subgroups.Add(new Subgroup
                {
                    Id = Ids.New(),
                    Name = sub,
                    DotColor = PaletteColors.NormalizeDot(string.IsNullOrWhiteSpace(dotColor) ? color : dotColor)
                });
            }
            Catalog.FindSpace(Document, spaceId)!.Groups.Add(group);
        });
        return OpResult.Done();
    }

    public OpResult UpdateGroup(string id, string name, string? color)
    {
        name = CleanName(name);
        if (name.Length == 0) return OpResult.Fail("Give the group a name.");
        if (Catalog.FindGroup(Document, id) == null) return OpResult.Fail("That group is no longer there.");
        var dot = string.IsNullOrWhiteSpace(color) ? "" : PaletteColors.NormalizeDot(color);
        Change("Updated group", () =>
        {
            var current = Catalog.FindGroup(Document, id);
            if (current == null) return;
            current.Value.Group.Name = name;
            current.Value.Group.Color = dot;
        });
        return OpResult.Done();
    }

    public OpResult SetGroupColor(string id, string? color)
    {
        if (Catalog.FindGroup(Document, id) == null) return OpResult.Fail("That group is no longer there.");
        var dot = string.IsNullOrWhiteSpace(color) ? "" : PaletteColors.NormalizeDot(color);
        if (dot == "neutral") dot = "";
        var changed = Change(string.IsNullOrEmpty(dot) ? "Cleared group colour" : "Group colour", () =>
        {
            var current = Catalog.FindGroup(Document, id);
            if (current != null) current.Value.Group.Color = dot;
        });
        if (!changed) return OpResult.Nope();
        return OpResult.Done();
    }

    public OpResult PromoteSubgroup(string subgroupId)
    {
        var hit = Catalog.FindSubgroup(Document, subgroupId);
        if (hit == null) return OpResult.Fail("That subgroup is no longer there.");
        var name = hit.Value.Subgroup.Name;
        Change("Moved " + name + " to its own group", () =>
        {
            var current = Catalog.FindSubgroup(Document, subgroupId);
            if (current == null) return;
            var parent = current.Value.Group;
            var sub = current.Value.Subgroup;
            var at = current.Value.Space.Groups.IndexOf(parent);
            parent.Subgroups.Remove(sub);
            current.Value.Space.Groups.Insert(Math.Max(0, at + 1), new Group
            {
                Id = Ids.New(),
                Name = sub.Name,
                Bookmarks = sub.Bookmarks
            });
        });
        return OpResult.Done();
    }

    public OpResult RenameGroup(string id, string name)
    {
        name = CleanName(name);
        if (name.Length == 0) return OpResult.Fail("Give the group a name.");
        if (Catalog.FindGroup(Document, id) == null) return OpResult.Fail("That group is no longer there.");
        Change("Renamed group", () => Catalog.FindGroup(Document, id)!.Value.Group.Name = name);
        return OpResult.Done();
    }

    public OpResult DeleteGroup(string id)
    {
        var hit = Catalog.FindGroup(Document, id);
        if (hit == null) return OpResult.Fail("That group is no longer there.");
        var name = hit.Value.Group.Name;
        Change("Deleted " + name, () =>
        {
            var current = Catalog.FindGroup(Document, id);
            current?.Space.Groups.RemoveAll(g => g.Id == id);
        });
        return OpResult.Done();
    }

    public void SetGroupCollapsed(string id, bool collapsed)
    {
        var hit = Catalog.FindGroup(Document, id);
        if (hit == null || hit.Value.Group.Collapsed == collapsed) return;
        hit.Value.Group.Collapsed = collapsed;
        Touch();
    }

    public OpResult NudgeGroup(string id, int delta)
    {
        var hit = Catalog.FindGroup(Document, id);
        if (hit == null) return OpResult.Fail("That group is no longer there.");
        var to = hit.Value.Index + Math.Sign(delta);
        if (delta == 0 || to < 0 || to >= hit.Value.Space.Groups.Count) return OpResult.Nope();
        Change("Reordered groups", () => Arrange.NudgeGroup(Document, id, delta));
        return OpResult.Done();
    }

    public OpResult MoveGroupToSpace(string groupId, string spaceId, int index)
    {
        var hit = Catalog.FindGroup(Document, groupId);
        if (hit == null) return OpResult.Fail("That group is no longer there.");
        var space = Catalog.FindSpace(Document, spaceId);
        if (space == null) return OpResult.Fail("Choose a space first.");
        var label = hit.Value.Space.Id == space.Id
            ? "Moved group"
            : "Moved group \"" + hit.Value.Group.Name + "\" to " + space.Name;
        var changed = Change(label, () => Arrange.MoveGroup(Document, groupId, spaceId, index));
        if (!changed) return OpResult.Nope();
        return OpResult.Done();
    }

    public OpResult ToggleGroupFlow(string groupId)
    {
        var hit = Catalog.FindGroup(Document, groupId);
        if (hit == null) return OpResult.Fail("That group is no longer there.");
        var changed = Change("Flow", () =>
        {
            var next = FlowRules.ToggleGroup(hit.Value.Space.Flow, hit.Value.Group.Flow, hit.Value.Group.HoldColumn);
            hit.Value.Group.Flow = next.Flow;
            hit.Value.Group.HoldColumn = next.HoldColumn;
        });
        if (!changed) return OpResult.Nope();
        return OpResult.Done();
    }

    public OpResult ToggleSpaceFlow(string spaceId)
    {
        var space = Catalog.FindSpace(Document, spaceId);
        if (space == null) return OpResult.Fail("That space is no longer there.");
        var changed = Change(space.Flow ? "Columns" : "Flow", () =>
        {
            space.Flow = !space.Flow;
            if (space.Flow)
            {
                foreach (var group in space.Groups)
                    group.HoldColumn = false;
            }
        });
        if (!changed) return OpResult.Nope();
        return OpResult.Done();
    }

    public OpResult AddSubgroup(string groupId, string name, string dotColor)
    {
        name = CleanName(name);
        if (name.Length == 0) return OpResult.Fail("Give the subgroup a name.");
        if (Catalog.FindGroup(Document, groupId) == null) return OpResult.Fail("Choose a group first.");
        var dot = PaletteColors.NormalizeDot(dotColor);
        Change("Added " + name, () =>
            Catalog.FindGroup(Document, groupId)!.Value.Group.Subgroups.Add(new Subgroup
            {
                Id = Ids.New(),
                Name = name,
                DotColor = dot
            }));
        return OpResult.Done();
    }

    public OpResult RenameSubgroup(string id, string name)
    {
        name = CleanName(name);
        if (name.Length == 0) return OpResult.Fail("Give the subgroup a name.");
        if (Catalog.FindSubgroup(Document, id) == null) return OpResult.Fail("That subgroup is no longer there.");
        Change("Renamed subgroup", () => Catalog.FindSubgroup(Document, id)!.Value.Subgroup.Name = name);
        return OpResult.Done();
    }

    public OpResult SetSubgroupDot(string id, string dotColor)
    {
        if (Catalog.FindSubgroup(Document, id) == null) return OpResult.Fail("That subgroup is no longer there.");
        var dot = PaletteColors.NormalizeDot(dotColor);
        Change("Changed subgroup colour", () => Catalog.FindSubgroup(Document, id)!.Value.Subgroup.DotColor = dot);
        return OpResult.Done();
    }

    public OpResult DeleteSubgroup(string id)
    {
        var hit = Catalog.FindSubgroup(Document, id);
        if (hit == null) return OpResult.Fail("That subgroup is no longer there.");
        var name = hit.Value.Subgroup.Name;
        Change("Deleted " + name, () =>
        {
            var current = Catalog.FindSubgroup(Document, id);
            current?.Group.Subgroups.RemoveAll(s => s.Id == id);
        });
        return OpResult.Done();
    }

    public void SetSubgroupCollapsed(string id, bool collapsed)
    {
        var hit = Catalog.FindSubgroup(Document, id);
        if (hit == null || hit.Value.Subgroup.Collapsed == collapsed) return;
        hit.Value.Subgroup.Collapsed = collapsed;
        Touch();
    }

    public OpResult NudgeSubgroup(string id, int delta)
    {
        var hit = Catalog.FindSubgroup(Document, id);
        if (hit == null) return OpResult.Fail("That subgroup is no longer there.");
        var to = hit.Value.Index + Math.Sign(delta);
        if (delta == 0 || to < 0 || to >= hit.Value.Group.Subgroups.Count) return OpResult.Nope();
        Change("Reordered subgroups", () => Arrange.NudgeSubgroup(Document, id, delta));
        return OpResult.Done();
    }

    public OpResult MoveSubgroup(string id, int index)
    {
        if (Catalog.FindSubgroup(Document, id) == null) return OpResult.Fail("That subgroup is no longer there.");
        Change("Reordered subgroups", () => Arrange.MoveSubgroup(Document, id, index));
        return OpResult.Done();
    }

    public OpResult AddBookmark(Bookmark? draft, string? groupId, string? subgroupId)
    {
        if (draft == null) return OpResult.Fail("Give the bookmark a title.");
        var error = BookmarkRules.Validate(draft);
        if (error != null) return OpResult.Fail(error);
        if (string.IsNullOrWhiteSpace(groupId)) return OpResult.Fail("Choose a group.");
        var group = Catalog.FindGroup(Document, groupId);
        if (group == null) return OpResult.Fail("Choose a group.");
        if (!string.IsNullOrEmpty(subgroupId) && group.Value.Group.Subgroups.All(s => s.Id != subgroupId))
            return OpResult.Fail("That subgroup is no longer there.");
        var copy = draft.Copy();
        Change("Added " + copy.Title, () =>
        {
            var destGroup = Catalog.FindGroup(Document, groupId)?.Group;
            if (destGroup == null) return;
            List<Bookmark>? list = destGroup.Bookmarks;
            if (!string.IsNullOrEmpty(subgroupId))
                list = destGroup.Subgroups.FirstOrDefault(s => s.Id == subgroupId)?.Bookmarks;
            list?.Add(copy);
        });
        return OpResult.Done();
    }

    public OpResult UpdateBookmark(Bookmark draft, string spaceId, string? groupId, string? subgroupId, string? newGroupName)
    {
        if (Catalog.FindBookmark(Document, draft.Id) == null)
            return OpResult.Fail("That bookmark is no longer there.");
        var error = BookmarkRules.Validate(draft);
        if (error != null) return OpResult.Fail(error);
        newGroupName = CleanName(newGroupName ?? "");
        if (newGroupName.Length == 0) newGroupName = null;
        if (newGroupName != null)
        {
            if (Catalog.FindSpace(Document, spaceId) == null)
                return OpResult.Fail("Choose a space for the new group.");
        }
        else
        {
            var group = Catalog.FindGroup(Document, groupId);
            if (group == null) return OpResult.Fail("Choose a group.");
            if (!string.IsNullOrEmpty(subgroupId) && group.Value.Group.Subgroups.All(s => s.Id != subgroupId))
                return OpResult.Fail("That subgroup is no longer there.");
        }

        var id = draft.Id;
        var copy = draft.Copy();
        copy.Id = id;
        Change("Updated " + copy.Title, () =>
        {
            var hit = Catalog.FindBookmark(Document, id);
            if (hit == null) return;
            List<Bookmark> dest;
            if (newGroupName != null)
            {
                var space = Catalog.FindSpace(Document, spaceId) ?? hit.Value.Space;
                var created = new Group { Id = Ids.New(), Name = newGroupName };
                space.Groups.Add(created);
                dest = created.Bookmarks;
            }
            else
            {
                var group = Catalog.FindGroup(Document, groupId)!.Value.Group;
                dest = string.IsNullOrEmpty(subgroupId)
                    ? group.Bookmarks
                    : group.Subgroups.First(s => s.Id == subgroupId).Bookmarks;
            }

            if (ReferenceEquals(hit.Value.List, dest)) dest[hit.Value.Index] = copy;
            else
            {
                hit.Value.List.RemoveAt(hit.Value.Index);
                dest.Add(copy);
            }
        });
        return OpResult.Done();
    }

    public OpResult DeleteBookmark(string id)
    {
        var hit = Catalog.FindBookmark(Document, id);
        if (hit == null) return OpResult.Fail("That bookmark is no longer there.");
        var title = hit.Value.Bookmark.Title;
        Change("Deleted " + title, () =>
        {
            var current = Catalog.FindBookmark(Document, id);
            if (current != null) current.Value.List.RemoveAt(current.Value.Index);
        });
        return OpResult.Done();
    }

    public OpResult SetHighlight(string id, string? color)
    {
        if (Catalog.FindBookmark(Document, id) == null) return OpResult.Fail("That bookmark is no longer there.");
        var normalized = PaletteColors.NormalizeHighlight(color);
        Change(normalized == null ? "Cleared highlight" : "Highlighted bookmark", () =>
        {
            var current = Catalog.FindBookmark(Document, id);
            if (current != null) current.Value.Bookmark.Highlight = normalized;
        });
        return OpResult.Done();
    }

    public OpResult NudgeBookmark(string id, int delta)
    {
        var hit = Catalog.FindBookmark(Document, id);
        if (hit == null) return OpResult.Fail("That bookmark is no longer there.");
        var to = hit.Value.Index + Math.Sign(delta);
        if (delta == 0 || to < 0 || to >= hit.Value.List.Count) return OpResult.Nope();
        Change("Reordered bookmarks", () => Arrange.NudgeBookmark(Document, id, delta));
        return OpResult.Done();
    }

    public OpResult MoveBookmarkAcross(string id, int direction)
    {
        var hit = Catalog.FindBookmark(Document, id);
        if (hit == null) return OpResult.Fail("That bookmark is no longer there.");
        var containers = Arrange.Containers(hit.Value.Space);
        var current = containers.FindIndex(c => ReferenceEquals(c.List, hit.Value.List));
        var next = current + Math.Sign(direction);
        if (direction == 0 || current < 0 || next < 0 || next >= containers.Count) return OpResult.Nope();
        Change("Moved bookmark", () => Arrange.MoveBookmarkAcross(Document, id, direction));
        return OpResult.Done();
    }

    public OpResult MoveSubgroupTo(string subgroupId, string destGroupId)
    {
        if (Catalog.FindSubgroup(Document, subgroupId) == null) return OpResult.Fail("That subgroup is no longer there.");
        if (Catalog.FindGroup(Document, destGroupId) == null) return OpResult.Fail("Choose a group.");
        Change("Moved subgroup", () => Arrange.MoveSubgroupTo(Document, subgroupId, destGroupId));
        return OpResult.Done();
    }

    public OpResult PasteBookmark(string? groupId, string? subgroupId, Bookmark? draft)
    {
        if (draft == null) return OpResult.Fail("Copy a bookmark first.");
        draft = draft.Copy();
        draft.Id = Ids.New();
        if (string.IsNullOrEmpty(groupId))
        {
            var spaceId = Document.ActiveSpaceId;
            var space = Catalog.FindSpace(Document, spaceId) ?? Document.Spaces.FirstOrDefault(s => s.IsMain);
            if (space == null) return OpResult.Fail("Choose a space first.");
            if (space.Groups.Count == 0)
            {
                var created = AddGroup(space.Id, "Pasted");
                if (!created.Ok) return created;
                groupId = space.Groups.LastOrDefault()?.Id;
            }
            else groupId = space.Groups[0].Id;
        }
        return AddBookmark(draft, groupId, subgroupId);
    }

    public void ApplySpaceBackground(string spaceId, AppearanceSettings source, bool plain)
    {
        var space = Catalog.FindSpace(Document, spaceId);
        if (space == null) return;
        space.OwnBackground = !plain;
        space.Background = plain ? BackgroundStyle.Solid : source.Background;
        space.BackgroundPreset = plain ? null : source.BackgroundPreset;
        space.GradientPreset = plain ? null : source.GradientPreset;
        space.BackgroundImagePath = plain ? null : source.BackgroundImagePath;
        space.ImageFit = source.ImageFit;
        Touch();
    }

    public OpResult MoveBookmarkTo(string bookmarkId, string groupId, string? subgroupId, int dropIndex)
    {
        if (Catalog.FindBookmark(Document, bookmarkId) == null) return OpResult.Fail("That bookmark is no longer there.");
        var group = Catalog.FindGroup(Document, groupId);
        if (group == null) return OpResult.Fail("Choose a group.");
        if (!string.IsNullOrEmpty(subgroupId) && group.Value.Group.Subgroups.All(s => s.Id != subgroupId))
            return OpResult.Fail("That subgroup is no longer there.");
        Change("Moved bookmark", () => Arrange.MoveBookmark(Document, bookmarkId, groupId, subgroupId, dropIndex));
        return OpResult.Done();
    }

    public void FoldSpace(string spaceId, bool folded)
    {
        var space = Catalog.FindSpace(Document, spaceId);
        if (space == null || space.Groups.Count == 0 || space.Folded == folded) return;
        Arrange.SetFolded(space, folded);
        Touch();
    }

    public void SetSpaceCollapsed(string spaceId, bool collapsed)
    {
        var space = Catalog.FindSpace(Document, spaceId);
        if (space == null || space.Groups.Count == 0) return;
        var changed = space.Folded != collapsed;
        space.Folded = collapsed;
        foreach (var group in space.Groups)
        {
            if (group.Collapsed != collapsed)
            {
                group.Collapsed = collapsed;
                changed = true;
            }
            foreach (var subgroup in group.Subgroups)
            {
                if (subgroup.Collapsed == collapsed) continue;
                subgroup.Collapsed = collapsed;
                changed = true;
            }
        }
        if (changed) Touch();
    }

    public OpResult ResetAll()
    {
        Document = TabzDocument.CreateNew();
        DocumentJson.EnsureInvariants(Document);
        _history.Clear();
        LastActionLabel = "Data cleared";
        Persist();
        Changed?.Invoke();
        return OpResult.Done();
    }

    public OpResult BulkDelete(IReadOnlyCollection<string> bookmarkIds, IReadOnlyCollection<string> groupIds)
    {
        var (bookmarks, groups) = CountDeletion(bookmarkIds, groupIds);
        if (bookmarks + groups == 0) return OpResult.Fail("Select bookmarks or groups first.");
        var label = groups > 0 && bookmarks > 0
            ? $"Deleted {bookmarks} bookmarks and {groups} groups"
            : groups > 1 ? $"Deleted {groups} groups"
            : groups == 1 ? "Deleted group"
            : bookmarks == 1 ? "Deleted bookmark"
            : $"Deleted {bookmarks} bookmarks";
        Change(label, () => Bulk.Delete(Document, bookmarkIds, groupIds));
        return OpResult.Done();
    }

    public OpResult BulkHighlight(IReadOnlyCollection<string> bookmarkIds, IReadOnlyCollection<string> groupIds, string? color)
    {
        if (!bookmarkIds.Any() && !groupIds.Any()) return OpResult.Fail("Select bookmarks or groups first.");
        var normalized = PaletteColors.NormalizeHighlight(color);
        var label = normalized == null
            ? "Cleared highlights"
            : bookmarkIds.Any() ? "Bookmarks highlighted" : "Groups highlighted";
        Change(label, () => Bulk.Highlight(Document, bookmarkIds, groupIds, normalized));
        return OpResult.Done();
    }

    public OpResult BulkMoveBookmarks(IReadOnlyCollection<string> bookmarkIds, IReadOnlyCollection<string> groupIds, string groupId, string? subgroupId)
    {
        if (!bookmarkIds.Any() && !groupIds.Any()) return OpResult.Fail("Select bookmarks or groups first.");
        var group = Catalog.FindGroup(Document, groupId);
        if (group == null) return OpResult.Fail("Choose a group.");
        if (!string.IsNullOrEmpty(subgroupId) && group.Value.Group.Subgroups.All(s => s.Id != subgroupId))
            return OpResult.Fail("That subgroup is no longer there.");
        Change("Moved selection", () => Bulk.MoveBookmarks(Document, bookmarkIds, groupIds, groupId, subgroupId));
        return OpResult.Done();
    }

    public OpResult BulkMoveGroups(IReadOnlyCollection<string> groupIds, string spaceId)
    {
        if (!groupIds.Any()) return OpResult.Fail("Select groups first.");
        if (Catalog.FindSpace(Document, spaceId) == null) return OpResult.Fail("Choose a space first.");
        Change(groupIds.Count == 1 ? "Moved group" : "Moved groups", () => Bulk.MoveGroups(Document, groupIds, spaceId));
        return OpResult.Done();
    }

    public OpResult Undo()
    {
        if (!_history.TryUndo(Snapshot(), out var previous, out var label)) return OpResult.Nope();
        Restore(previous);
        LastActionLabel = "Undone · " + label;
        Persist();
        Changed?.Invoke();
        return OpResult.Done();
    }

    public OpResult Redo()
    {
        if (!_history.TryRedo(Snapshot(), out var next, out var label)) return OpResult.Nope();
        Restore(next);
        LastActionLabel = "Redone · " + label;
        Persist();
        Changed?.Invoke();
        return OpResult.Done();
    }

    public void SetAppearance(AppearanceSettings appearance)
    {
        Document.Appearance = appearance.Copy();
        Touch();
    }

    public void SetSettings(AppSettings settings)
    {
        var copy = settings.Copy();
        copy.DataFilePath = DataFilePath;
        Document.Settings = copy;
        Touch();
    }

    public void CompleteFirstRun()
    {
        if (Document.HasCompletedFirstRun) return;
        Document.HasCompletedFirstRun = true;
        Touch();
    }

    public OpResult SetDataFilePath(string newPath)
    {
        if (string.IsNullOrWhiteSpace(newPath)) return OpResult.Fail("Choose a data file.");
        newPath = Path.GetFullPath(newPath.Trim());
        if (Directory.Exists(newPath))
            newPath = Path.Combine(newPath, DataLocator.FileName);
        var dir = Path.GetDirectoryName(newPath);
        if (string.IsNullOrEmpty(dir)) return OpResult.Fail("That data path isn't usable.");
        Directory.CreateDirectory(dir);

        var old = DataFilePath;
        var oldFav = FaviconStore.FolderFor(old);
        DataFilePath = newPath;
        DataLocator.WritePointer(AppDirectory, newPath);
        if (!string.Equals(Path.GetFullPath(old), Path.GetFullPath(newPath), StringComparison.OrdinalIgnoreCase)
            && Directory.Exists(oldFav))
        {
            var fav = FaviconStore.FolderFor(newPath);
            Directory.CreateDirectory(fav);
            foreach (var file in Directory.EnumerateFiles(oldFav))
            {
                var dest = Path.Combine(fav, Path.GetFileName(file));
                if (!File.Exists(dest)) File.Copy(file, dest);
            }
        }

        LastActionLabel = null;
        Persist();
        Changed?.Invoke();
        return OpResult.Done();
    }

    public OpResult ImportNetscape(string html, string? targetSpaceId, string? newSpaceName = null)
    {
        var import = NetscapeBookmarks.Parse(html);
        if (!import.Spaces.Any(s => s.Groups.Count > 0))
            return OpResult.Fail("No bookmarks were found in that file.");
        var added = 0;
        var changed = Change("Imported bookmarks", () =>
        {
            var previous = Document.ActiveSpaceId;
            string? created = null;
            if (!import.Structured && !string.IsNullOrWhiteSpace(newSpaceName))
            {
                var space = new Space
                {
                    Id = Ids.New(),
                    Name = UniqueSpaceName(Document, newSpaceName),
                    OwnBackground = false
                };
                Document.Spaces.Add(space);
                created = space.Id;
                targetSpaceId = space.Id;
                Document.ActiveSpaceId = space.Id;
            }
            added = NetscapeBookmarks.Apply(Document, import, targetSpaceId);
            if (added == 0 && created != null)
            {
                Document.Spaces.RemoveAll(s => s.Id == created);
                Document.ActiveSpaceId = previous;
            }
            if (added > 0)
                _nextLabel = "Imported " + added + (added == 1 ? " bookmark" : " bookmarks");
        });
        if (!changed || added == 0) return OpResult.Fail("Those bookmarks are already in Tabz.");
        return OpResult.Done();
    }

    public OpResult MoveBookmarkToSpace(string bookmarkId, string spaceId)
    {
        var hit = Catalog.FindBookmark(Document, bookmarkId);
        if (hit == null) return OpResult.Fail("That bookmark is no longer there.");
        var space = Catalog.FindSpace(Document, spaceId);
        if (space == null) return OpResult.Fail("That space is no longer there.");
        if (hit.Value.Space.Id == space.Id) return OpResult.Nope();
        var title = hit.Value.Bookmark.Title;
        var label = "Moved \"" + title + "\" to " + space.Name;
        var changed = Change(label, () =>
        {
            var dest = space.Groups.FirstOrDefault();
            if (dest == null)
            {
                dest = new Group { Id = Ids.New(), Name = "General" };
                space.Groups.Add(dest);
            }
            Arrange.MoveBookmark(Document, bookmarkId, dest.Id, null, int.MaxValue);
        });
        if (!changed) return OpResult.Nope();
        return OpResult.Done();
    }

    public string ExportNetscape() => NetscapeBookmarks.Export(Document);

    public OpResult ImportMergeJson(string json)
    {
        TabzDocument incoming;
        try
        {
            incoming = DocumentJson.Parse(json);
            DocumentJson.EnsureInvariants(incoming);
        }
        catch (Exception)
        {
            return OpResult.Fail("That file isn't a Tabz JSON backup.");
        }

        var changed = Change("Merged backup", () => JsonMerge.Apply(Document, incoming));
        if (!changed) return OpResult.Fail("Nothing new to merge.");
        return OpResult.Done();
    }

    public string ExportJson() => DocumentJson.Serialize(Document);

    public OpResult ApplyTemplate(string templateId, IReadOnlyCollection<string> enabledIds, string spaceId)
    {
        var error = Templates.Check(Document, templateId, enabledIds, spaceId);
        if (error != null) return OpResult.Fail(error);
        var changed = Change("Added from template", () => Templates.Apply(Document, templateId, enabledIds, spaceId));
        if (!changed) return OpResult.Fail("Those links are already in this space.");
        return OpResult.Done();
    }

    private (int Bookmarks, int Groups) CountDeletion(IReadOnlyCollection<string> bookmarkIds, IReadOnlyCollection<string> groupIds)
    {
        var groups = new HashSet<string>(groupIds, StringComparer.Ordinal);
        var bookmarks = new HashSet<string>(bookmarkIds, StringComparer.Ordinal);
        var groupCount = 0;
        foreach (var space in Document.Spaces)
        {
            foreach (var group in space.Groups)
            {
                if (!groups.Contains(group.Id)) continue;
                groupCount++;
                foreach (var bookmark in Catalog.Enumerate(group))
                    bookmarks.Remove(bookmark.Id);
            }
        }
        var bookmarkCount = 0;
        foreach (var hit in Catalog.AllBookmarks(Document))
        {
            if (bookmarks.Contains(hit.Bookmark.Id)) bookmarkCount++;
        }
        return (bookmarkCount, groupCount);
    }

    private string? _nextLabel;

    private static string UniqueSpaceName(TabzDocument document, string name)
    {
        var trimmed = CleanName(name);
        if (trimmed.Length == 0) trimmed = "Imported";
        if (document.Spaces.All(s => !s.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase))) return trimmed;
        for (var n = 2; n < 100; n++)
        {
            var candidate = trimmed + " " + n;
            if (candidate.Length > 80) candidate = candidate[..80];
            if (document.Spaces.All(s => !s.Name.Equals(candidate, StringComparison.OrdinalIgnoreCase))) return candidate;
        }
        return trimmed;
    }

    private bool Change(string label, Action body)
    {
        var backup = DocumentJson.Clone(Document);
        var before = Snapshot();
        _nextLabel = null;
        try
        {
            body();
            DocumentJson.EnsureInvariants(Document);
            var after = Snapshot();
            if (before == after)
            {
                LastActionLabel = null;
                _nextLabel = null;
                return false;
            }
            _history.Push(label, before);
            LastActionLabel = _nextLabel ?? label;
            _nextLabel = null;
            Persist();
            Changed?.Invoke();
            return true;
        }
        catch
        {
            Document = backup;
            LastActionLabel = null;
            _nextLabel = null;
            throw;
        }
    }

    private void Touch()
    {
        DocumentJson.EnsureInvariants(Document);
        LastActionLabel = null;
        Persist();
        Changed?.Invoke();
    }

    private void Persist()
    {
        try
        {
            Document.Settings.DataFilePath = DataFilePath;
            AtomicFile.Write(DataFilePath, DocumentJson.Serialize(Document));
            LastSaveError = null;
        }
        catch (Exception ex)
        {
            LastSaveError = ex.Message;
            return;
        }

        try
        {
            if (Document.Settings.DropboxBackupEnabled && !string.IsNullOrWhiteSpace(Document.Settings.DropboxBackupFolder))
            {
                var result = DropboxBackup.Mirror(
                    DataFilePath,
                    Document.Settings.DropboxBackupFolder,
                    DateTime.Now,
                    DropboxBackup.DefaultRetentionDays);
                LastBackupError = result.Success ? null : result.Error;
            }
            else
            {
                LastBackupError = null;
            }
        }
        catch (Exception ex)
        {
            LastBackupError = ex.Message;
        }
    }

    private string Snapshot() => JsonSerializer.Serialize(new SpaceSnapshot
    {
        ActiveSpaceId = Document.ActiveSpaceId,
        Spaces = Document.Spaces
    }, DocumentJson.Options);

    private void Restore(string json)
    {
        var snap = JsonSerializer.Deserialize<SpaceSnapshot>(json, DocumentJson.Options)
            ?? throw new FormatException("The undo snapshot was empty.");
        var appearance = Document.Appearance;
        var settings = Document.Settings;
        var firstRun = Document.HasCompletedFirstRun;
        Document.Spaces = snap.Spaces ?? new List<Space>();
        Document.ActiveSpaceId = snap.ActiveSpaceId ?? "";
        Document.Appearance = appearance;
        Document.Settings = settings;
        Document.HasCompletedFirstRun = firstRun;
        DocumentJson.EnsureInvariants(Document);
    }

    private static string CleanName(string? name)
    {
        var cleaned = (name ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
        return cleaned.Length > 80 ? cleaned[..80] : cleaned;
    }

    private static string Quarantine(string path)
    {
        var dir = Path.GetDirectoryName(path) ?? Directory.GetCurrentDirectory();
        var dest = Path.Combine(dir, "tabz-data.corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..6] + ".json");
        File.Move(path, dest);
        return dest;
    }

    private sealed class SpaceSnapshot
    {
        public string? ActiveSpaceId { get; set; }
        public List<Space>? Spaces { get; set; }
    }

    private sealed class History
    {
        private const int Limit = 50;
        private readonly List<Entry> _undo = new();
        private readonly List<Entry> _redo = new();

        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;
        public string? UndoLabel => _undo.Count == 0 ? null : _undo[^1].Label;
        public string? RedoLabel => _redo.Count == 0 ? null : _redo[^1].Label;

        public void Clear()
        {
            _undo.Clear();
            _redo.Clear();
        }

        public void Push(string label, string json)
        {
            _redo.Clear();
            _undo.Add(new Entry(label, json));
            if (_undo.Count > Limit) _undo.RemoveAt(0);
        }

        public bool TryUndo(string current, out string previous, out string label)
        {
            if (_undo.Count == 0)
            {
                previous = "";
                label = "";
                return false;
            }
            var entry = _undo[^1];
            _undo.RemoveAt(_undo.Count - 1);
            _redo.Add(new Entry(entry.Label, current));
            if (_redo.Count > Limit) _redo.RemoveAt(0);
            previous = entry.Json;
            label = entry.Label;
            return true;
        }

        public bool TryRedo(string current, out string next, out string label)
        {
            if (_redo.Count == 0)
            {
                next = "";
                label = "";
                return false;
            }
            var entry = _redo[^1];
            _redo.RemoveAt(_redo.Count - 1);
            _undo.Add(new Entry(entry.Label, current));
            if (_undo.Count > Limit) _undo.RemoveAt(0);
            next = entry.Json;
            label = entry.Label;
            return true;
        }

        private sealed record Entry(string Label, string Json);
    }
}
