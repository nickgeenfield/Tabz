namespace Tabz.App;

internal sealed class MainForm : Form, IDesk
{
    private readonly Library _library;
    private readonly FaviconClient _favicons = new();
    private readonly List<Palette> _owned = new();
    private readonly TopBar _top = new();
    private readonly NavPane _nav = new();
    private readonly BoardView _board = new();
    private readonly Panel _bulk = new() { Height = 52, Width = 560, Visible = false };
    private readonly Label _bulkLabel = new() { AutoSize = false };
    private readonly QuietButton _highlight = new() { Label = "Highlight", Width = 110, Height = 34 };
    private readonly QuietButton _move = new() { Label = "Move", Width = 88, Height = 34 };
    private readonly QuietButton _remove = new() { Label = "Delete", Width = 88, Height = 34 };
    private readonly QuietButton _done = new() { Label = "×", Width = 36, Height = 34, Flat = true };
    private readonly ToastBar _toast = new();
    private readonly NotifyIcon _tray;
    private readonly System.Windows.Forms.Timer _toastTimer = new() { Interval = (int)ToastTiming.Lifetime.TotalMilliseconds };
    private readonly HashSet<string> _selectedBookmarks = new(StringComparer.Ordinal);
    private readonly HashSet<string> _selectedGroups = new(StringComparer.Ordinal);
    private readonly WorkSession _session = new();
    private readonly WheelRouter _wheel;
    private Palette _theme;
    private string _appearanceKey = "";
    private string _query = "";
    private bool _keepMode;
    private bool _bulkMode;
    private bool _savingBounds;
    private bool _ready;
    private bool _laying;
    private string? _focusId;
    private string? _onlyGroup;

    public MainForm(Library library)
    {
        LiveAccent.Start();
        _library = library;
        _wheel = new WheelRouter(this);
        Application.AddMessageFilter(_wheel);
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
        trayMenu.Items.Add("Open Tabz", null, (_, _) => RestoreFromTray());
        trayMenu.Items.Add("Exit", null, (_, _) => Close());
        _tray.ContextMenuStrip = trayMenu;
        _tray.DoubleClick += (_, _) => RestoreFromTray();
        MinimumSize = new Size(960, 640);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = _theme.Page;
        KeyPreview = true;
        ApplyStartupBounds();
        _nav.Width = 248;
        Controls.Add(_board);
        Controls.Add(_nav);
        Controls.Add(_bulk);
        Controls.Add(_top);
        Controls.Add(_toast);
        BuildBulk();
        _toast.UndoClicked += () => { HideToast(); Finish(_library.Undo()); };
        _toast.RedoClicked += () => { HideToast(); Finish(_library.Redo()); };
        _toast.Dismissed += HideToast;
        _toastTimer.Tick += (_, _) => HideToast();
        _top.SpaceSelected += id => { HideToast(); _onlyGroup = null; _library.SetActiveSpace(id); RefreshBoard(); };
        _top.AddSpace += AddSpace;
        _top.RenameSpace += id => Rename("Rename space", "Space name", name => _library.RenameSpace(id, name), CurrentName(id));
        _top.DeleteSpace += id => Finish(_library.DeleteSpace(id));
        _top.AddSubgroup += CreateSubgroup;
        _top.ReorderSpace += (id, index) => Finish(_library.MoveSpace(id, index));
        _top.MoveGroupToSpace += (group, space) => Finish(_library.MoveGroupToSpace(group, space, int.MaxValue));
        _top.ToggleFold += ToggleFold;
        _top.ToggleLayout += ToggleLayout;
        _top.ModePicked += PickMode;
        _top.ToggleLock += () => { _session.ToggleLock(); RefreshBoard(); };
        _top.ToggleFlow += ToggleSpaceFlow;
        _top.QueryChanged += text => { _query = text ?? ""; RefreshBoard(); };
        _top.QueryDismissed += () => DismissSearch();
        _top.CycleTheme += CycleTheme;
        _top.OpenStyle += OpenSettings;
        _top.OpenData += ShowDataMenu;
        _top.OpenCreate += ShowCreateMenu;
        _nav.SpaceChosen += id => { _onlyGroup = null; _library.SetActiveSpace(id); RefreshBoard(); };
        _nav.GroupChosen += id => { _onlyGroup = id; RefreshBoard(); };
        _nav.AddGroup += NewGroup;
        _board.QuerySpace = screen => _top.SpaceAt(screen);
        _board.HighlightSpace = id => _top.HighlightSpace(id);
        _library.Changed += () => OnLibraryChanged(true);
        Resize += (_, _) =>
        {
            PlaceChrome();
            if (_ready && WindowState == FormWindowState.Minimized && _library.Document.Settings.MinimizeToTray)
            {
                ShowInTaskbar = false;
                Hide();
            }
        };
        ResizeEnd += (_, _) => SaveBounds();
        FormClosing += (_, _) => SaveBounds();
        RefreshBoard();
        _ready = true;
        PerformLayout();
    }

    public Palette Theme => _theme;
    public AppearanceSettings Appearance
    {
        get
        {
            var space = _library.Document.Spaces.FirstOrDefault(s => s.Id == _library.Document.ActiveSpaceId);
            return space == null ? _library.Document.Appearance : SpaceLook.Effective(space, _library.Document.Appearance);
        }
    }
    public bool Bulk => _bulkMode;
    public WorkMode Mode => _session.Mode;
    public string SearchQuery => _query;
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
        BookmarkClip.Remember(bookmark);
        var text = LaunchTargets.For(bookmark);
        if (string.IsNullOrWhiteSpace(text)) text = bookmark.Title;
        try
        {
            if (!string.IsNullOrWhiteSpace(text)) WindowsShell.Copy(text);
            ShowToast("Copied");
        }
        catch (Exception ex) { Prompts.Tell(this, _theme, ex.Message); }
    }

    public void PasteInto(string? groupId, string? subgroupId)
    {
        var draft = BookmarkClip.PasteDraft();
        if (draft == null)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    var text = Clipboard.GetText().Trim();
                    if (UrlUtil.TryNormalizeWeb(text, out var url, out _))
                        draft = new Bookmark { Title = url, Kind = BookmarkKind.Web, Url = url };
                }
            }
            catch { /* clipboard can be busy */ }
        }
        if (draft == null)
        {
            ShowToast("Copy a bookmark first");
            return;
        }
        Finish(_library.PasteBookmark(groupId ?? FocusedGroup(), subgroupId ?? FocusedSubgroup(), draft));
    }

    public void MoveSubgroupTo(string subgroupId, string groupId) => Finish(_library.MoveSubgroupTo(subgroupId, groupId));

    public void MoveSubgroup(string subgroupId)
    {
        var choice = BulkMoveForm.Pick(this, _theme, _library.Document, false, true);
        if (choice?.GroupId == null && string.IsNullOrWhiteSpace(choice?.NewGroupName)) return;
        var groupId = ResolveDestination(choice!.Value);
        if (groupId == null) return;
        Finish(_library.MoveSubgroupTo(subgroupId, groupId));
    }

    private string? ResolveDestination(BulkChoice choice)
    {
        if (!string.IsNullOrWhiteSpace(choice.NewGroupName))
        {
            var spaceId = choice.SpaceId ?? ActiveId();
            var added = _library.AddGroup(spaceId, choice.NewGroupName, null, null, "blue");
            if (!added.Ok) { Finish(added); return null; }
            return _library.Document.Spaces.FirstOrDefault(s => s.Id == spaceId)?.Groups.LastOrDefault()?.Id;
        }
        return choice.GroupId;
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
    public void SetGroupColor(string id, string? color) => Finish(_library.SetGroupColor(id, color));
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

    public void RenameGroup(string id)
    {
        var hit = Catalog.FindGroup(_library.Document, id);
        if (hit == null) return;
        var answer = GroupEditor.Edit(this, _theme, hit.Value.Group.Name, hit.Value.Group.Color);
        if (answer == null) return;
        Finish(_library.UpdateGroup(id, answer.Value.Name, answer.Value.Color));
    }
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

    public void MoveBookmarkToSpace(string bookmarkId, string spaceId) =>
        Finish(_library.MoveBookmarkToSpace(bookmarkId, spaceId));

    public void MoveGroupOntoSpace(string groupId, string spaceId) =>
        Finish(_library.MoveGroupToSpace(groupId, spaceId, int.MaxValue));

    public bool GroupFlows(string groupId)
    {
        var hit = Catalog.FindGroup(_library.Document, groupId);
        return hit != null && FlowRules.Shows(hit.Value.Space.Flow, hit.Value.Group.Flow, hit.Value.Group.HoldColumn);
    }

    public bool SpaceFlows()
    {
        var space = _library.Document.Spaces.FirstOrDefault(s => s.Id == ActiveId());
        return space?.Flow == true;
    }

    public void ToggleGroupFlow(string groupId) => Finish(_library.ToggleGroupFlow(groupId));

    public void ToggleSpaceFlow() => Finish(_library.ToggleSpaceFlow(ActiveId()));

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
    public void NewSpace() => AddSpace();
    public void OpenStyling() => OpenSettings();

    public void MoveBookmark(string bookmarkId)
    {
        var choice = BulkMoveForm.Pick(this, _theme, _library.Document, false, true);
        if (choice == null) return;
        var groupId = ResolveDestination(choice.Value);
        if (groupId == null) return;
        Finish(_library.MoveBookmarkTo(bookmarkId, groupId, choice.Value.SubgroupId, int.MaxValue));
    }

    public void PromoteSubgroup(string subgroupId) => Finish(_library.PromoteSubgroup(subgroupId));

    public void OfferMoveGroup(string groupId)
    {
        var menu = CalmMenu.Create(_theme);
        foreach (var space in _library.Document.Spaces)
        {
            var id = space.Id;
            menu.Items.Add(CalmMenu.Item(space.Name, () => Finish(_library.MoveGroupToSpace(groupId, id, int.MaxValue))));
        }
        menu.Show(Cursor.Position);
    }

    public void DismissSearch()
    {
        var had = _query.Length > 0;
        _query = "";
        _top.ClearSearch();
        if (had) RefreshBoard();
        else FocusSafe.Activate(this, _board);
    }

    public void CopyGroup(string groupId)
    {
        var hit = Catalog.FindGroup(_library.Document, groupId);
        if (hit == null) return;
        var lines = new List<string>();
        void Take(Bookmark bookmark)
        {
            var text = bookmark.Kind switch
            {
                BookmarkKind.Email => string.IsNullOrWhiteSpace(bookmark.EmailTo) ? "" : "mailto:" + bookmark.EmailTo,
                BookmarkKind.File or BookmarkKind.Folder => string.IsNullOrWhiteSpace(bookmark.Path) ? bookmark.Url : bookmark.Path,
                _ => bookmark.Url
            };
            if (!string.IsNullOrWhiteSpace(text)) lines.Add(text);
        }
        foreach (var bookmark in hit.Value.Group.Bookmarks) Take(bookmark);
        foreach (var subgroup in hit.Value.Group.Subgroups)
            foreach (var bookmark in subgroup.Bookmarks) Take(bookmark);
        if (lines.Count == 0)
        {
            ShowToast("No links to copy");
            return;
        }
        try
        {
            Clipboard.SetText(string.Join(Environment.NewLine, lines));
            ShowToast(lines.Count == 1 ? "Link copied" : "Links copied");
        }
        catch
        {
            ShowToast("Couldn't copy");
        }
    }
    public void ShowTemplates() => OpenTemplates();

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.K)) { _top.FocusSearch(); return true; }
        if (keyData == (Keys.Control | Keys.Z)) { Finish(_library.Undo()); return true; }
        if (keyData == (Keys.Control | Keys.Y) || keyData == (Keys.Control | Keys.Shift | Keys.Z)) { Finish(_library.Redo()); return true; }
        if (keyData == (Keys.Control | Keys.N)) { CreateBookmark(FocusedGroup(), FocusedSubgroup()); return true; }
        if (keyData == (Keys.Control | Keys.V)) { PasteInto(FocusedGroup(), FocusedSubgroup()); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.N)) { AddGroup(); return true; }
        if (keyData == (Keys.Control | Keys.Oemcomma)) { OpenSettings(); return true; }
        if (keyData == Keys.Escape && (_query.Length > 0 || _top.SearchHasFocus)) { DismissSearch(); return true; }
        if (keyData == Keys.Escape && _bulkMode) { PickMode(WorkMode.View); return true; }
        if (keyData == Keys.Delete)
        {
            var selected = _selectedBookmarks.Count + _selectedGroups.Count;
            var choice = DeleteKey.Choose(TypingInText(), selected, !string.IsNullOrEmpty(_focusId));
            if (choice == DeleteKeyTarget.None) return false;
            if (choice == DeleteKeyTarget.Selection)
            {
                Finish(_library.BulkDelete(_selectedBookmarks, _selectedGroups));
                _selectedBookmarks.Clear();
                _selectedGroups.Clear();
                RefreshBoard();
            }
            else DeleteFocused();
            return true;
        }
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

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == LiveAccent.ColorizationChanged)
            LiveAccent.Refresh();
        base.WndProc(ref m);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Application.RemoveMessageFilter(_wheel);
        _toastTimer.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _favicons.Dispose();
        ShellIconCache.Shared.Dispose();
        foreach (var palette in _owned) palette.Dispose();
        base.OnFormClosed(e);
    }

    private void OnLibraryChanged(bool toast)
    {
        if (_savingBounds || IsDisposed) return;
        if (!_keepMode)
            _session.CompleteAction();
        SyncMode();
        var key = AppearanceKey(Appearance) + "|" + _library.Document.ActiveSpaceId;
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
        _top.Render(_library, _theme, _session, _query);
        StyleBulk();
        PlaceChrome();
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
            var groupId = ResolveDestination(choice.Value);
            if (choice.Value.MoveBookmarks && groupId != null)
                Finish(_library.BulkMoveBookmarks(_selectedBookmarks, choice.Value.MoveGroups ? Array.Empty<string>() : _selectedGroups, groupId, choice.Value.SubgroupId));
        };
        _remove.Click += (_, _) =>
        {
            Finish(_library.BulkDelete(_selectedBookmarks, _selectedGroups));
            _selectedBookmarks.Clear();
            _selectedGroups.Clear();
            RefreshBoard();
        };
        _done.Click += (_, _) => PickMode(WorkMode.View);
        _bulk.Resize += (_, _) => LayoutBulk();
    }

    private void StyleBulk()
    {
        _bulk.Visible = _bulkMode && (_selectedBookmarks.Count > 0 || _selectedGroups.Count > 0);
        _bulk.BackColor = _theme.Pill;
        _bulkLabel.ForeColor = _theme.Ink;
        var count = _selectedBookmarks.Count;
        _bulkLabel.Text = count == 1 ? "1 Bookmark" : count + " Bookmarks";
        foreach (var button in new[] { _highlight, _move, _remove, _done })
            button.Theme = _theme;
        _done.Primary = false;
        _done.Flat = true;
        LayoutBulk();
        PlaceChrome();
    }

    private void LayoutBulk()
    {
        _bulkLabel.SetBounds(20, 12, 280, 32);
        var x = _bulk.Width - 20;
        _done.SetBounds(x - 36, 11, 36, 34);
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
        PlaceChrome();
        _toast.BringToFront();
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void HideToast()
    {
        _toastTimer.Stop();
        if (_toast.Visible) _toast.Visible = false;
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        if (_laying)
        {
            base.OnLayout(levent);
            return;
        }
        _laying = true;
        try
        {
            if (_ready)
            {
                var topH = Math.Max(64, _top.Height);
                _top.SetBounds(0, 0, Math.Max(0, ClientSize.Width), topH);
                var navW = _nav.Visible ? _nav.Width : 0;
                var body = Math.Max(0, ClientSize.Height - topH);
                _nav.SetBounds(0, topH, navW, body);
                _board.SetBounds(navW, topH, Math.Max(0, ClientSize.Width - navW), body);
            }
        }
        finally
        {
            _laying = false;
        }
        base.OnLayout(levent);
    }

    private void PlaceChrome()
    {
        var width = Math.Min(560, Math.Max(360, ClientSize.Width - 80));
        var top = _top.Bottom + 8;
        if (_bulk.Visible)
        {
            _bulk.SetBounds((ClientSize.Width - width) / 2, top, width, 52);
            _bulk.BringToFront();
            top += 60;
        }
        var toastWidth = Math.Min(480, width);
        _toast.SetBounds((ClientSize.Width - toastWidth) / 2, top, toastWidth, 44);
    }

    private void OpenSearch() => _top.FocusSearch();

    private void OpenSettings()
    {
        _keepMode = true;
        using var settings = new SettingsForm(_library, _theme);
        settings.ShowDialog(this);
        _keepMode = false;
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
        var request = BookmarkEditor.Show(this, _theme, _library.Document, null, ActiveId(), groupId, subgroupId,
            (space, name) => _library.AddGroup(space, name),
            (group, name, color) => _library.AddSubgroup(group, name, color));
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
        var request = BookmarkEditor.Show(this, _theme, _library.Document, hit.Value.Bookmark, hit.Value.Space.Id, hit.Value.Group.Id, hit.Value.Subgroup?.Id,
            (space, name) => _library.AddGroup(space, name),
            (group, name, color) => _library.AddSubgroup(group, name, color));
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
        var answer = GroupEditor.Show(this, _theme, _library.Document, ActiveId());
        if (answer == null) return;
        Finish(_library.AddGroup(answer.Value.SpaceId, answer.Value.Name, answer.Value.Subgroup, answer.Value.Dot, answer.Value.Dot));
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
        var allClosed = space.Groups.All(g => g.Collapsed && g.Subgroups.All(s => s.Collapsed));
        _keepMode = true;
        _library.SetSpaceCollapsed(space.Id, !allClosed);
        _keepMode = false;
    }

    private void ToggleLayout()
    {
        _keepMode = true;
        var next = _library.Document.Settings.Layout == DesktopLayout.Sidebar ? DesktopLayout.Main : DesktopLayout.Sidebar;
        SetLayout(next);
        _keepMode = false;
    }

    private void PickMode(WorkMode mode)
    {
        _session.Select(mode);
        SyncMode();
        RefreshBoard();
    }

    private void SyncMode()
    {
        var bulk = _session.Mode == WorkMode.Bulk;
        if (_bulkMode && !bulk)
        {
            _selectedBookmarks.Clear();
            _selectedGroups.Clear();
        }
        _bulkMode = bulk;
    }

    private void CycleTheme()
    {
        _keepMode = true;
        var next = _library.Document.Appearance.Copy();
        next.Theme = next.Theme switch
        {
            ThemeMode.System => ThemeMode.Light,
            ThemeMode.Light => ThemeMode.Dark,
            _ => ThemeMode.System
        };
        _library.SetAppearance(next);
        _keepMode = false;
        ShowToast(next.Theme switch
        {
            ThemeMode.Light => "Light theme",
            ThemeMode.Dark => "Dark theme",
            _ => "System theme"
        });
    }

    public void ImportBookmarks()
    {
        DataActions.ImportHtml(this, _library, _theme);
        _query = "";
        _top.ClearSearch();
        _board.ResetScroll();
        RefreshBoard();
    }

    private void ShowDataMenu()
    {
        var menu = CalmMenu.Create(_theme);
        menu.Items.Add(CalmMenu.Item("Import browser HTML", ImportBookmarks));
        menu.Items.Add(CalmMenu.Item("Export HTML", () => DataActions.ExportHtml(this, _library)));
        menu.Items.Add(CalmMenu.Item("Export JSON backup", () => DataActions.ExportJson(this, _library)));
        menu.Items.Add(CalmMenu.Item("Import JSON backup", () => DataActions.MergeJson(this, _library, _theme)));
        menu.Items.Add(CalmMenu.Item("Templates", OpenTemplates));
        menu.Items.Add(CalmMenu.Item("Clear data", () => DataActions.Reset(this, _library, _theme)));
        menu.Show(_top, new Point(_top.Width - 220, _top.Height - 8));
    }

    private void ShowCreateMenu()
    {
        var menu = CalmMenu.Create(_theme);
        menu.Items.Add(CalmMenu.Item("New bookmark", () => CreateBookmark(FocusedGroup(), FocusedSubgroup())));
        menu.Items.Add(CalmMenu.Item("New group", AddGroup));
        menu.Items.Add(CalmMenu.Item("New subgroup", CreateSubgroup));
        menu.Items.Add(CalmMenu.Item("New space", AddSpace));
        menu.Items.Add(CalmMenu.Item("Templates", OpenTemplates));
        menu.Items.Add(CalmMenu.Item("Import", ImportBookmarks));
        menu.Show(_top, new Point(_top.Width - 180, _top.Height - 8));
    }

    private void CreateSubgroup()
    {
        var groupId = FocusedGroup() ?? _library.Document.Spaces.FirstOrDefault(s => s.Id == ActiveId())?.Groups.FirstOrDefault()?.Id;
        if (groupId == null)
        {
            Prompts.Tell(this, _theme, "Add a group first.");
            return;
        }
        var answer = Prompts.AskSubgroup(this, _theme);
        if (answer == null) return;
        Finish(_library.AddSubgroup(groupId, answer.Value.Name, answer.Value.Color));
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

    private static bool TypingInText()
    {
        var control = Form.ActiveForm?.ActiveControl;
        while (control is ContainerControl container && container.ActiveControl != null && container.ActiveControl != control)
            control = container.ActiveControl;
        return control is TextBoxBase or ComboBox or NumericUpDown;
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
            appearance.ColumnGap, appearance.RowGap, appearance.BackgroundPreset, appearance.GradientPreset, appearance.BackgroundImagePath, appearance.ImageFit);

    private void RestoreFromTray()
    {
        ShowInTaskbar = true;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void EditAppearance(Action<AppearanceSettings> edit)
    {
        var next = _library.Document.Appearance.Copy();
        edit(next);
        _library.SetAppearance(next);
        var plain = string.IsNullOrEmpty(next.BackgroundImagePath)
            && string.IsNullOrEmpty(next.BackgroundPreset)
            && string.IsNullOrEmpty(next.GradientPreset)
            && next.Background == BackgroundStyle.Solid;
        _library.ApplySpaceBackground(ActiveId(), next, plain);
    }
}

internal static class DataActions
{
    public static void ImportHtml(IWin32Window owner, Library library, Palette theme)
    {
        using var dialog = new OpenFileDialog { Title = "Import bookmarks", Filter = "Bookmark HTML|*.html;*.htm|All files|*.*" };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;
        var html = File.ReadAllText(dialog.FileName);
        var parsed = NetscapeBookmarks.Parse(html);
        OpResult op;
        if (parsed.Structured)
        {
            op = library.ImportNetscape(html, null);
        }
        else
        {
            var current = library.Document.Spaces.FirstOrDefault(s => s.Id == library.Document.ActiveSpaceId)?.Name ?? "Main";
            var choice = Prompts.AskImport(owner, theme, current, ImportNames.Suggest(dialog.FileName));
            if (choice == null) return;
            op = choice.Value.NewSpace
                ? library.ImportNetscape(html, null, choice.Value.Name)
                : library.ImportNetscape(html, library.Document.ActiveSpaceId);
        }
        if (!op.Ok) Prompts.Tell(owner, theme, op.Error ?? "Nothing was imported.");
    }

    public static void ExportHtml(IWin32Window owner, Library library)
    {
        using var dialog = new SaveFileDialog { Title = "Export bookmarks", Filter = "Bookmark HTML|*.html", FileName = "tabz-bookmarks.html" };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;
        File.WriteAllText(dialog.FileName, library.ExportNetscape());
    }

    public static void ExportJson(IWin32Window owner, Library library)
    {
        using var dialog = new SaveFileDialog { Title = "Export JSON backup", Filter = "JSON|*.json", FileName = "tabz-data.json" };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;
        File.WriteAllText(dialog.FileName, library.ExportJson());
    }

    public static void MergeJson(IWin32Window owner, Library library, Palette theme)
    {
        using var dialog = new OpenFileDialog { Title = "Import a JSON backup", Filter = "JSON|*.json|All files|*.*" };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;
        var op = library.ImportMergeJson(File.ReadAllText(dialog.FileName));
        if (!op.Ok) Prompts.Tell(owner, theme, op.Error ?? "Nothing was imported.");
    }

    public static void Reset(IWin32Window owner, Library library, Palette theme)
    {
        if (MessageBox.Show(owner, "Clear every space, group, and bookmark in this Tabz file?", "Clear data", MessageBoxButtons.OKCancel, MessageBoxIcon.None) != DialogResult.OK)
            return;
        var op = library.ResetAll();
        if (!op.Ok) Prompts.Tell(owner, theme, op.Error ?? "Couldn't clear the data.");
    }
}

internal sealed class WheelRouter : IMessageFilter
{
    private readonly MainForm _form;

    public WheelRouter(MainForm form) => _form = form;

    public bool PreFilterMessage(ref Message message)
    {
        if (message.Msg != 0x020A || _form.IsDisposed) return false;
        var control = Control.FromHandle(message.HWnd);
        if (control == null || control.FindForm() != _form) return false;
        if (control is TextBoxBase or ComboBox) return false;
        for (var cursor = control; cursor != null; cursor = cursor.Parent)
        {
            if (cursor is BoardView board)
            {
                board.ApplyWheel(Delta(message.WParam));
                return true;
            }
            if (cursor is NavPane nav)
            {
                nav.ApplyWheel(Delta(message.WParam));
                return true;
            }
        }
        return false;
    }

    private static int Delta(IntPtr value) => (short)((value.ToInt64() >> 16) & 0xFFFF);
}
