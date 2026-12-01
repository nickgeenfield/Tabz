namespace Tabz.App;

internal sealed class MainForm : Form, IDesk
{
    private readonly Library _library;
    private readonly FaviconClient _favicons = new();
    private readonly List<Palette> _owned = new();
    private readonly TopBar _top = new();
    private readonly NavPane _nav = new();
    private readonly BoardView _board = new();
    private readonly Panel _bulk = new() { Height = 56, Visible = false };
    private readonly Label _bulkLabel = new() { AutoSize = false };
    private readonly QuietButton _highlight = new() { Label = "Highlight", Width = 110, Height = 34 };
    private readonly QuietButton _move = new() { Label = "Move", Width = 88, Height = 34 };
    private readonly QuietButton _remove = new() { Label = "Delete", Width = 88, Height = 34 };
    private readonly QuietButton _done = new() { Label = "Done", Primary = true, Width = 88, Height = 34 };
    private readonly ToastBar _toast = new();
    private readonly NotifyIcon _tray;
    private readonly System.Windows.Forms.Timer _toastTimer = new() { Interval = 5600 };
    private readonly HashSet<string> _selectedBookmarks = new(StringComparer.Ordinal);
    private readonly HashSet<string> _selectedGroups = new(StringComparer.Ordinal);
    private Palette _theme;
    private string _appearanceKey = "";
    private bool _bulkMode;
    private bool _savingBounds;
    private bool _ready;
    private string? _focusId;
    private string? _onlyGroup;

    public MainForm(Library library)
    {
        _library = library;
        _theme = Palette.Create(library.Document.Appearance);
        _owned.Add(_theme);
        _appearanceKey = AppearanceKey(library.Document.Appearance);
        Text = "Tabz";
        Icon = AppIcons.Icon;
        _tray = new NotifyIcon
        {
            Icon = AppIcons.Icon,
            Visible = true,
            Text = "Tabz"
        };
        var trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("Show Tabz", null, (_, _) => RestoreFromTray());
        trayMenu.Items.Add("Exit", null, (_, _) => Close());
        _tray.ContextMenuStrip = trayMenu;
        _tray.DoubleClick += (_, _) => RestoreFromTray();
        MinimumSize = new Size(960, 640);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = _theme.Page;
        KeyPreview = true;
        ApplyStartupBounds();
        _board.Dock = DockStyle.Fill;
        _nav.Dock = DockStyle.Left;
        _nav.Width = 248;
        _bulk.Dock = DockStyle.Bottom;
        _top.Dock = DockStyle.Top;
        Controls.Add(_board);
        Controls.Add(_nav);
        Controls.Add(_bulk);
        Controls.Add(_top);
        Controls.Add(_toast);
        BuildBulk();
        _toast.UndoClicked += () => Finish(_library.Undo());
        _toast.RedoClicked += () => Finish(_library.Redo());
        _toast.MouseEnter += (_, _) => _toastTimer.Stop();
        _toast.MouseLeave += (_, _) => { if (_toast.Visible) _toastTimer.Start(); };
        _toastTimer.Tick += (_, _) => _toast.Visible = false;
        _top.SpaceSelected += id => { _onlyGroup = null; _library.SetActiveSpace(id); RefreshBoard(); };
        _top.AddSpace += AddSpace;
        _top.RenameSpace += id => Rename("Rename space", "Space name", name => _library.RenameSpace(id, name), CurrentName(id));
        _top.DeleteSpace += id => Finish(_library.DeleteSpace(id));
        _top.ReorderSpace += (id, index) => Finish(_library.MoveSpace(id, index));
        _top.MoveGroupToSpace += (group, space) => Finish(_library.MoveGroupToSpace(group, space, int.MaxValue));
        _top.ToggleFold += ToggleFold;
        _top.ToggleBulk += ToggleBulk;
        _top.ShowBoard += () => SetLayout(DesktopLayout.Main);
        _top.ShowSidebar += () => SetLayout(DesktopLayout.Sidebar);
        _top.Search += OpenSearch;
        _top.Settings += OpenSettings;
        _nav.SpaceChosen += id => { _onlyGroup = null; _library.SetActiveSpace(id); RefreshBoard(); };
        _nav.GroupChosen += id => { _onlyGroup = id; RefreshBoard(); };
        _nav.AddGroup += NewGroup;
        _library.Changed += () => OnLibraryChanged(true);
        Resize += (_, _) => PlaceToast();
        ResizeEnd += (_, _) => SaveBounds();
        FormClosing += (_, _) => SaveBounds();
        RefreshBoard();
        _ready = true;
    }

    public Palette Theme => _theme;
    public AppearanceSettings Appearance => _library.Document.Appearance;
    public bool Bulk => _bulkMode;
    public string? FocusId => _focusId;
    internal Palette CurrentPalette => _theme;

    public bool IsBookmarkSelected(string id) => _selectedBookmarks.Contains(id);
    public bool IsGroupSelected(string id) => _selectedGroups.Contains(id);
    public Image? PeekFavicon(string? url) => _favicons.Peek(url);

    public void WantFavicon(string url, Control owner, Action<Image?> ready)
    {
        if (_library.Document.Appearance.Icons == IconMode.Glyphs) return;
        _favicons.Request(url, _library.DataFilePath, owner, ready);
    }

    public void Activate(Bookmark bookmark)
    {
        var target = LaunchTargets.For(bookmark);
        if (string.IsNullOrWhiteSpace(target)) return;
        try { WindowsShell.Open(target); }
        catch (Exception ex) { Prompts.Tell(this, _theme, "Couldn't open this shortcut. " + ex.Message); }
    }

    public void CopyBookmark(Bookmark bookmark)
    {
        var text = LaunchTargets.For(bookmark);
        if (string.IsNullOrWhiteSpace(text)) return;
        try
        {
            WindowsShell.Copy(text);
            ShowToast("Copied");
        }
        catch (Exception ex) { Prompts.Tell(this, _theme, ex.Message); }
    }

    public void EditBookmark(Bookmark bookmark) => EditExisting(bookmark);

    public void DeleteBookmark(string id) => Finish(_library.DeleteBookmark(id));
    public void Reveal(Bookmark bookmark)
    {
        if (string.IsNullOrWhiteSpace(bookmark.Path)) return;
        try { WindowsShell.Reveal(bookmark.Path); }
        catch (Exception ex) { Prompts.Tell(this, _theme, ex.Message); }
    }

    public void Highlight(string id, string? color) => Finish(_library.SetHighlight(id, color));
    public void OpenAllGroup(string groupId) => OpenGroupLinks(groupId);
    public void OpenAllSubgroup(string subgroupId) => OpenSubgroupLinks(subgroupId);
    public void ToggleGroup(string id)
    {
        var hit = Catalog.FindGroup(_library.Document, id);
        if (hit != null) _library.SetGroupCollapsed(id, !hit.Value.Group.Collapsed);
    }

    public void ToggleSubgroup(string id)
    {
        var hit = Catalog.FindSubgroup(_library.Document, id);
        if (hit != null) _library.SetSubgroupCollapsed(id, !hit.Value.Subgroup.Collapsed);
    }

    public void RenameGroup(string id) => Rename("Rename group", "Group name", name => _library.RenameGroup(id, name), GroupName(id));
    public void RenameSubgroup(string id) => Rename("Rename subgroup", "Subgroup name", name => _library.RenameSubgroup(id, name), SubgroupName(id));
    public void DeleteGroup(string id) => Finish(_library.DeleteGroup(id));
    public void DeleteSubgroup(string id) => Finish(_library.DeleteSubgroup(id));
    public void AddBookmark(string groupId, string? subgroupId) => CreateBookmark(groupId, subgroupId);
    public void AddSubgroup(string groupId)
    {
        var answer = Prompts.AskSubgroup(this, _theme);
        if (answer == null) return;
        Finish(_library.AddSubgroup(groupId, answer.Value.Name, answer.Value.Color));
    }

    public void SetDot(string subgroupId, string color) => Finish(_library.SetSubgroupDot(subgroupId, color));

    public void SelectBookmark(string id)
    {
        var entered = !_bulkMode;
        _bulkMode = true;
        if (!_selectedBookmarks.Add(id)) _selectedBookmarks.Remove(id);
        if (entered) RefreshBoard();
        else
        {
            StyleBulk();
            _board.InvalidateBookmark(id);
        }
    }

    public void SelectGroup(string id)
    {
        var entered = !_bulkMode;
        _bulkMode = true;
        if (!_selectedGroups.Add(id)) _selectedGroups.Remove(id);
        if (entered) RefreshBoard();
        else
        {
            StyleBulk();
            _board.InvalidateGroup(id);
        }
    }

    public void Focus(string id) => _focusId = id;

    public void DropBookmark(string bookmarkId, string groupId, string? subgroupId, int index) =>
        Finish(_library.MoveBookmarkTo(bookmarkId, groupId, subgroupId, index));

    public void DropGroup(string groupId, int index)
    {
        var hit = Catalog.FindGroup(_library.Document, groupId);
        if (hit == null) return;
        Finish(_library.MoveGroupToSpace(groupId, hit.Value.Space.Id, index));
    }

    public void DropSubgroup(string subgroupId, int index) => Finish(_library.MoveSubgroup(subgroupId, index));
    public void MoveBookmarkToGroup(string bookmarkId, string groupId) =>
        Finish(_library.MoveBookmarkTo(bookmarkId, groupId, null, int.MaxValue));
    public void SetPastel(string id) => EditAppearance(appearance =>
    {
        appearance.BackgroundPreset = id;
        appearance.GradientPreset = null;
        appearance.BackgroundImagePath = null;
        appearance.Background = BackgroundStyle.Solid;
    });
    public void SetGradient(string id) => EditAppearance(appearance =>
    {
        appearance.GradientPreset = id;
        appearance.BackgroundPreset = null;
        appearance.BackgroundImagePath = null;
    });
    public void SetPattern(BackgroundStyle style) => EditAppearance(appearance =>
    {
        appearance.Background = style;
        appearance.BackgroundPreset = null;
        appearance.GradientPreset = null;
        appearance.BackgroundImagePath = null;
    });
    public void SetImageFit(ImageFit fit) => EditAppearance(appearance => appearance.ImageFit = fit);
    public void ClearBackgroundImage() => EditAppearance(appearance => appearance.BackgroundImagePath = null);
    public void PickBackgroundImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Background image",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.webp;*.bmp|All files|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var stream = File.OpenRead(dialog.FileName);
            using var image = Image.FromStream(stream);
            _ = image.Width;
        }
        catch
        {
            Prompts.Tell(this, _theme, "Tabz couldn't read that image. PNG, JPG, and BMP work most reliably.");
            return;
        }
        EditAppearance(appearance =>
        {
            appearance.BackgroundImagePath = dialog.FileName;
            appearance.BackgroundPreset = null;
            appearance.GradientPreset = null;
        });
    }
    public void NewGroup() => AddGroup();
    public void ShowTemplates() => OpenTemplates();

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.K)) { OpenSearch(); return true; }
        if (keyData == (Keys.Control | Keys.Z)) { Finish(_library.Undo()); return true; }
        if (keyData == (Keys.Control | Keys.Y) || keyData == (Keys.Control | Keys.Shift | Keys.Z)) { Finish(_library.Redo()); return true; }
        if (keyData == (Keys.Control | Keys.N)) { CreateBookmark(FocusedGroup(), FocusedSubgroup()); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.N)) { AddGroup(); return true; }
        if (keyData == (Keys.Control | Keys.Oemcomma)) { OpenSettings(); return true; }
        if (keyData == Keys.Escape && _bulkMode) { ToggleBulk(); return true; }
        if (keyData == Keys.Delete) { DeleteFocused(); return true; }
        if (keyData == (Keys.Alt | Keys.Up)) { Nudge(-1, false); return true; }
        if (keyData == (Keys.Alt | Keys.Down)) { Nudge(1, false); return true; }
        if (keyData == (Keys.Alt | Keys.Left)) { Nudge(-1, true); return true; }
        if (keyData == (Keys.Alt | Keys.Right)) { Nudge(1, true); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Native.UseDarkTitle(this, _theme.Dark);
        if (!string.IsNullOrEmpty(_library.RecoveredFrom))
            Prompts.Tell(this, _theme, "Tabz couldn't read the data file, so this is a fresh start. The previous file was kept beside it.");
        var any = _library.Document.Spaces.SelectMany(s => s.Groups).Any(g => g.Bookmarks.Count > 0 || g.Subgroups.Any(sg => sg.Bookmarks.Count > 0));
        if (!_library.Document.HasCompletedFirstRun && !any)
            BeginInvoke(new Action(OpenTemplatesFirstRun));
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        _appearanceKey = "";
        OnLibraryChanged(false);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _toastTimer.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _favicons.Dispose();
        foreach (var palette in _owned) palette.Dispose();
        base.OnFormClosed(e);
    }

    private void OnLibraryChanged(bool toast)
    {
        if (_savingBounds || IsDisposed) return;
        var key = AppearanceKey(_library.Document.Appearance);
        if (key != _appearanceKey)
        {
            _appearanceKey = key;
            var created = Palette.Create(_library.Document.Appearance);
            _owned.Add(created);
            _theme = created;
            BackColor = _theme.Page;
            Native.UseDarkTitle(this, _theme.Dark);
        }
        RefreshBoard();
        if (!toast) return;
        if (!string.IsNullOrEmpty(_library.LastSaveError)) ShowToast("Couldn't save. " + _library.LastSaveError);
        else if (!string.IsNullOrEmpty(_library.LastActionLabel)) ShowToast(_library.LastActionLabel);
    }

    private void RefreshBoard()
    {
        var sidebar = _library.Document.Settings.Layout == DesktopLayout.Sidebar;
        var active = _library.Document.Spaces.FirstOrDefault(s => s.Id == ActiveId());
        if (_onlyGroup != null && (active == null || active.Groups.All(g => g.Id != _onlyGroup)))
            _onlyGroup = null;
        _nav.Visible = sidebar;
        if (sidebar) _nav.Render(_library.Document, ActiveId(), _theme, this);
        _board.BackColor = _theme.Page;
        _board.Render(new RenderMode
        {
            Document = _library.Document,
            SpaceId = ActiveId(),
            Desk = this,
            OnlyGroupId = sidebar ? _onlyGroup : null,
            SingleColumn = sidebar
        });
        var space = _library.Document.Spaces.FirstOrDefault(s => s.Id == ActiveId());
        Text = "Tabz — " + (space?.Name ?? "Main");
        _top.Render(_library, _theme, _bulkMode);
        StyleBulk();
        PlaceToast();
    }

    private void BuildBulk()
    {
        _bulk.Controls.AddRange(new Control[] { _bulkLabel, _highlight, _move, _remove, _done });
        _highlight.Click += (_, _) =>
        {
            var menu = CalmMenu.Create(_theme);
            menu.Items.Add(CalmMenu.Item("None", () => Finish(_library.BulkHighlight(_selectedBookmarks, _selectedGroups, null))));
            foreach (var color in PaletteColors.Highlights)
            {
                var chosen = color;
                menu.Items.Add(CalmMenu.Item(PaletteColors.Label(chosen), () => Finish(_library.BulkHighlight(_selectedBookmarks, _selectedGroups, chosen))));
            }
            menu.Show(_highlight, new Point(0, _highlight.Height));
        };
        _move.Click += (_, _) =>
        {
            if (_selectedBookmarks.Count == 0 && _selectedGroups.Count == 0)
            {
                Prompts.Tell(this, _theme, "Select bookmarks or groups first.");
                return;
            }
            var choice = BulkMoveForm.Pick(this, _theme, _library.Document, _selectedGroups.Count > 0, _selectedBookmarks.Count > 0);
            if (choice == null) return;
            if (choice.Value.MoveGroups && choice.Value.SpaceId != null)
                Finish(_library.BulkMoveGroups(_selectedGroups, choice.Value.SpaceId));
            if (choice.Value.MoveBookmarks && choice.Value.GroupId != null)
                Finish(_library.BulkMoveBookmarks(_selectedBookmarks, choice.Value.MoveGroups ? Array.Empty<string>() : _selectedGroups, choice.Value.GroupId, choice.Value.SubgroupId));
        };
        _remove.Click += (_, _) =>
        {
            Finish(_library.BulkDelete(_selectedBookmarks, _selectedGroups));
            _selectedBookmarks.Clear();
            _selectedGroups.Clear();
            RefreshBoard();
        };
        _done.Click += (_, _) => ToggleBulk();
        _bulk.Resize += (_, _) => LayoutBulk();
    }

    private void StyleBulk()
    {
        _bulk.Visible = _bulkMode;
        _bulk.BackColor = _theme.Page;
        _bulkLabel.ForeColor = _theme.Muted;
        _bulkLabel.Text = _selectedBookmarks.Count + " bookmarks, " + _selectedGroups.Count + " groups";
        foreach (var button in new[] { _highlight, _move, _remove, _done })
            button.Theme = _theme;
        _done.Primary = true;
        LayoutBulk();
    }

    private void LayoutBulk()
    {
        _bulkLabel.SetBounds(20, 12, 280, 32);
        var x = _bulk.Width - 20;
        _done.SetBounds(x - 88, 11, 88, 34);
        _remove.SetBounds(_done.Left - 96, 11, 88, 34);
        _move.SetBounds(_remove.Left - 96, 11, 88, 34);
        _highlight.SetBounds(_move.Left - 118, 11, 110, 34);
    }

    private void ShowToast(string message)
    {
        _toast.Theme = _theme;
        _toast.Message = message;
        _toast.CanUndo = _library.CanUndo;
        _toast.CanRedo = _library.CanRedo;
        _toast.Visible = true;
        _toast.Invalidate();
        PlaceToast();
        _toast.BringToFront();
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void PlaceToast()
    {
        var width = Math.Min(520, Math.Max(280, ClientSize.Width - 80));
        var bottom = ClientSize.Height - 18 - (_bulk.Visible ? _bulk.Height : 0);
        _toast.SetBounds((ClientSize.Width - width) / 2, bottom - 44, width, 44);
    }

    private void OpenSearch()
    {
        using var search = new SearchForm(_library, _theme);
        if (search.ShowDialog(this) == DialogResult.OK && search.Chosen is SearchHit hit)
        {
            var found = Catalog.FindBookmark(_library.Document, hit.BookmarkId);
            if (found != null) Activate(found.Value.Bookmark);
        }
    }

    private void OpenSettings()
    {
        using var settings = new SettingsForm(_library, _theme);
        settings.ShowDialog(this);
        OnLibraryChanged(false);
    }

    private void OpenTemplates()
    {
        var pick = TemplateForm.Pick(this, _theme);
        if (pick == null) return;
        Finish(_library.ApplyTemplate(pick.Value.Id, pick.Value.Links, ActiveId()));
    }

    private void OpenTemplatesFirstRun()
    {
        var pick = TemplateForm.Pick(this, _theme);
        if (pick != null)
            Finish(_library.ApplyTemplate(pick.Value.Id, pick.Value.Links, ActiveId()));
        _library.CompleteFirstRun();
    }

    private async void OpenGroupLinks(string groupId)
    {
        var hit = Catalog.FindGroup(_library.Document, groupId);
        if (hit == null) return;
        await OpenLinks(LaunchTargets.WebLinks(hit.Value.Group));
    }

    private async void OpenSubgroupLinks(string subgroupId)
    {
        var hit = Catalog.FindSubgroup(_library.Document, subgroupId);
        if (hit == null) return;
        await OpenLinks(LaunchTargets.WebLinks(hit.Value.Subgroup));
    }

    private async Task OpenLinks(IReadOnlyList<string> links)
    {
        if (links.Count == 0)
        {
            Prompts.Tell(this, _theme, "There are no web links to open.");
            return;
        }
        foreach (var link in links)
        {
            try { WindowsShell.Open(link); }
            catch (Exception ex)
            {
                Prompts.Tell(this, _theme, "Couldn't open " + link + ". " + ex.Message);
                return;
            }
            var delay = LaunchTargets.OpenAllDelayMilliseconds(_library.Document.Appearance.ReducedMotion);
            if (delay > 0) await Task.Delay(delay);
        }
    }

    private void CreateBookmark(string? groupId, string? subgroupId)
    {
        if (string.IsNullOrEmpty(groupId))
        {
            AddGroup();
            groupId = _library.Document.Spaces.FirstOrDefault(s => s.Id == ActiveId())?.Groups.LastOrDefault()?.Id;
            if (string.IsNullOrEmpty(groupId)) return;
        }
        var request = BookmarkEditor.Show(this, _theme, _library.Document, null, ActiveId(), groupId, subgroupId);
        if (request == null || request.Delete) return;
        if (!string.IsNullOrWhiteSpace(request.NewGroupName))
        {
            var added = _library.AddGroup(request.SpaceId, request.NewGroupName);
            if (!added.Ok) { Finish(added); return; }
            var created = _library.Document.Spaces.FirstOrDefault(s => s.Id == request.SpaceId)?.Groups.LastOrDefault();
            if (created == null) return;
            Finish(_library.AddBookmark(request.Bookmark, created.Id, null));
            return;
        }
        if (string.IsNullOrEmpty(request.GroupId))
        {
            Prompts.Tell(this, _theme, "Choose a group.");
            return;
        }
        Finish(_library.AddBookmark(request.Bookmark, request.GroupId, request.SubgroupId));
    }

    private void EditExisting(Bookmark bookmark)
    {
        var hit = Catalog.FindBookmark(_library.Document, bookmark.Id);
        if (hit == null) return;
        var request = BookmarkEditor.Show(this, _theme, _library.Document, hit.Value.Bookmark, hit.Value.Space.Id, hit.Value.Group.Id, hit.Value.Subgroup?.Id);
        if (request == null) return;
        if (request.Delete)
        {
            Finish(_library.DeleteBookmark(bookmark.Id));
            return;
        }
        Finish(_library.UpdateBookmark(request.Bookmark, request.SpaceId, request.GroupId, request.SubgroupId, request.NewGroupName));
    }

    private void AddSpace()
    {
        var name = Prompts.Ask(this, _theme, "New space", "Space name");
        if (string.IsNullOrWhiteSpace(name)) return;
        Finish(_library.AddSpace(name));
    }

    private void AddGroup()
    {
        var name = Prompts.Ask(this, _theme, "New group", "Group name");
        if (string.IsNullOrWhiteSpace(name)) return;
        Finish(_library.AddGroup(ActiveId(), name));
    }

    private void Rename(string title, string label, Func<string, OpResult> apply, string current)
    {
        var name = Prompts.Ask(this, _theme, title, label, current);
        if (string.IsNullOrWhiteSpace(name)) return;
        Finish(apply(name));
    }

    private void ToggleFold()
    {
        var space = _library.Document.Spaces.FirstOrDefault(s => s.Id == ActiveId());
        if (space == null || space.Groups.Count == 0) return;
        _library.FoldSpace(space.Id, !space.Folded);
    }

    private void ToggleBulk()
    {
        _bulkMode = !_bulkMode;
        if (!_bulkMode)
        {
            _selectedBookmarks.Clear();
            _selectedGroups.Clear();
        }
        RefreshBoard();
    }

    private void SetLayout(DesktopLayout layout)
    {
        if (_library.Document.Settings.Layout == layout) return;
        var settings = _library.Document.Settings.Copy();
        settings.Layout = layout;
        _library.SetSettings(settings);
    }

    private void Nudge(int direction, bool lateral)
    {
        if (string.IsNullOrEmpty(_focusId)) return;
        var id = _focusId;
        if (Catalog.FindSpace(_library.Document, id) != null) Finish(_library.NudgeSpace(id, direction));
        else if (Catalog.FindGroup(_library.Document, id) != null) Finish(_library.NudgeGroup(id, direction));
        else if (Catalog.FindSubgroup(_library.Document, id) != null) Finish(_library.NudgeSubgroup(id, direction));
        else if (Catalog.FindBookmark(_library.Document, id) != null)
            Finish(lateral ? _library.MoveBookmarkAcross(id, direction) : _library.NudgeBookmark(id, direction));
    }

    private void DeleteFocused()
    {
        if (string.IsNullOrEmpty(_focusId)) return;
        var id = _focusId;
        if (Catalog.FindBookmark(_library.Document, id) != null) Finish(_library.DeleteBookmark(id));
        else if (Catalog.FindSubgroup(_library.Document, id) != null) Finish(_library.DeleteSubgroup(id));
        else if (Catalog.FindGroup(_library.Document, id) != null) Finish(_library.DeleteGroup(id));
    }

    private string? FocusedGroup()
    {
        if (!string.IsNullOrEmpty(_focusId))
        {
            var group = Catalog.FindGroup(_library.Document, _focusId);
            if (group != null) return group.Value.Group.Id;
            var subgroup = Catalog.FindSubgroup(_library.Document, _focusId);
            if (subgroup != null) return subgroup.Value.Group.Id;
            var bookmark = Catalog.FindBookmark(_library.Document, _focusId);
            if (bookmark != null) return bookmark.Value.Group.Id;
        }
        return _library.Document.Spaces.FirstOrDefault(s => s.Id == ActiveId())?.Groups.FirstOrDefault()?.Id;
    }

    private string? FocusedSubgroup()
    {
        if (string.IsNullOrEmpty(_focusId)) return null;
        var subgroup = Catalog.FindSubgroup(_library.Document, _focusId);
        if (subgroup != null) return subgroup.Value.Subgroup.Id;
        return Catalog.FindBookmark(_library.Document, _focusId)?.Subgroup?.Id;
    }

    private void Finish(OpResult result)
    {
        if (!result.Ok && !result.Silent && !string.IsNullOrEmpty(result.Error))
            Prompts.Tell(this, _theme, result.Error);
    }

    private string ActiveId() =>
        _library.Document.Spaces.Any(s => s.Id == _library.Document.ActiveSpaceId)
            ? _library.Document.ActiveSpaceId
            : _library.Document.Spaces.First(s => s.IsMain).Id;

    private string CurrentName(string id) => _library.Document.Spaces.FirstOrDefault(s => s.Id == id)?.Name ?? "";
    private string GroupName(string id) => Catalog.FindGroup(_library.Document, id)?.Group.Name ?? "";
    private string SubgroupName(string id) => Catalog.FindSubgroup(_library.Document, id)?.Subgroup.Name ?? "";

    private void ApplyStartupBounds()
    {
        var settings = _library.Document.Settings;
        try
        {
            var width = Math.Max(960, settings.WindowWidth);
            var height = Math.Max(640, settings.WindowHeight);
            if (settings.WindowX is int x && settings.WindowY is int y)
            {
                var probe = new Rectangle(x, y, Math.Min(width, 240), Math.Min(height, 180));
                var visible = Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(probe));
                if (visible)
                {
                    StartPosition = FormStartPosition.Manual;
                    Bounds = new Rectangle(x, y, width, height);
                }
            }
            if (StartPosition != FormStartPosition.Manual)
            {
                StartPosition = FormStartPosition.CenterScreen;
                Size = new Size(width, height);
            }
            if (settings.WindowMaximized) WindowState = FormWindowState.Maximized;
        }
        catch
        {
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 840);
        }
    }

    private void SaveBounds()
    {
        if (!_ready || _savingBounds || WindowState == FormWindowState.Minimized) return;
        var settings = _library.Document.Settings.Copy();
        settings.WindowMaximized = WindowState == FormWindowState.Maximized;
        if (WindowState == FormWindowState.Normal)
        {
            settings.WindowX = Location.X;
            settings.WindowY = Location.Y;
            settings.WindowWidth = Width;
            settings.WindowHeight = Height;
        }
        _savingBounds = true;
        try { _library.SetSettings(settings); }
        finally { _savingBounds = false; }
    }

    private static string AppearanceKey(AppearanceSettings appearance) =>
        string.Join("|",
            appearance.Theme, appearance.FontId, appearance.Density, appearance.Corners, appearance.Background,
            appearance.TitleStyle, appearance.Surface, appearance.Columns, appearance.ColumnCount, appearance.FixedColumnWidth,
            appearance.Icons, appearance.ShowCopyButtons, appearance.ReducedMotion, appearance.Monochrome,
            appearance.ColumnGap, appearance.BackgroundPreset, appearance.GradientPreset, appearance.BackgroundImagePath, appearance.ImageFit);

    private void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void EditAppearance(Action<AppearanceSettings> edit)
    {
        var next = _library.Document.Appearance.Copy();
        edit(next);
        _library.SetAppearance(next);
    }
}
