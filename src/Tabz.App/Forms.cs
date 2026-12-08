namespace Tabz.App;

internal sealed class SearchForm : Form
{
    private readonly Library _library;
    private readonly Palette _theme;
    private readonly TextField _query;
    private readonly ListBox _list;
    private readonly QuietButton _scope;
    private readonly Label _hint;
    private bool _all;
    private Font? _small;

    public SearchHit? Chosen { get; private set; }

    public SearchForm(Library library, Palette theme)
    {
        _library = library;
        _theme = theme;
        _all = library.Document.Settings.SearchAllSpaces;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(620, 460);
        BackColor = theme.Pill;
        Font = new Font(theme.Family, 11f, FontStyle.Regular, GraphicsUnit.Point);
        _small = new Font(theme.Family, 8.5f, FontStyle.Regular, GraphicsUnit.Point);
        KeyPreview = true;
        AppIcons.Apply(this);
        _query = new TextField(theme, "Search titles, links, paths") { Location = new Point(16, 16), Width = 588, Height = 40 };
        _query.Box.Font = new Font(theme.Family, 13f, FontStyle.Regular, GraphicsUnit.Point);
        _scope = new QuietButton { Theme = theme, Flat = true, Height = 28, Width = 140, Location = new Point(16, 64) };
        _hint = new Label { ForeColor = theme.Faint, BackColor = theme.Pill, AutoSize = false, Bounds = new Rectangle(170, 66, 420, 22), Text = "↑↓ move   Enter open   Tab all spaces   Esc close" };
        _list = new ListBox
        {
            Location = new Point(16, 100),
            Size = new Size(588, 340),
            BorderStyle = BorderStyle.None,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 48,
            IntegralHeight = false,
            BackColor = theme.Pill,
            ForeColor = theme.Ink
        };
        _list.DrawItem += DrawHit;
        _list.DoubleClick += (_, _) => Choose();
        _query.Box.TextChanged += (_, _) => Fill();
        _scope.Click += (_, _) => { _all = !_all; Fill(); };
        Controls.AddRange(new Control[] { _query, _scope, _hint, _list });
        Fill();
        Shown += (_, _) => FocusSafe.Focus(_query.Box);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Escape:
                DialogResult = DialogResult.Cancel;
                return true;
            case Keys.Down:
                MoveSelection(1);
                return true;
            case Keys.Up:
                MoveSelection(-1);
                return true;
            case Keys.Enter:
                Choose();
                return true;
            case Keys.Tab:
                _all = !_all;
                Fill();
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        using var path = Geo.Round(new RectangleF(0, 0, Width, Height), 14);
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(_theme.Line);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    private void Fill()
    {
        var hits = SearchService.Search(_library.Document, _query.Box.Text, _library.Document.ActiveSpaceId, _all);
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var hit in hits.Take(40)) _list.Items.Add(hit);
        if (_list.Items.Count > 0) _list.SelectedIndex = 0;
        _list.EndUpdate();
        _scope.Label = _all ? "All spaces" : "This space";
        _scope.Active = _all;
    }

    private void MoveSelection(int delta)
    {
        if (_list.Items.Count == 0) return;
        var next = Math.Clamp((_list.SelectedIndex < 0 ? 0 : _list.SelectedIndex) + delta, 0, _list.Items.Count - 1);
        _list.SelectedIndex = next;
    }

    private void Choose()
    {
        if (_list.SelectedItem is not SearchHit hit) return;
        Chosen = hit;
        DialogResult = DialogResult.OK;
    }

    private void DrawHit(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || _list.Items[e.Index] is not SearchHit hit) return;
        var selected = (e.State & DrawItemState.Selected) != 0;
        using var back = new SolidBrush(selected ? _theme.Hover : _theme.Pill);
        e.Graphics.FillRectangle(back, e.Bounds);
        var slot = new Rectangle(e.Bounds.Left + 8, e.Bounds.Top + 16, 16, 16);
        if (!BookmarkArt.TryDrawShell(e.Graphics, slot, hit.Kind, hit.Target, DeviceDpi, this))
        {
            var kind = hit.Kind switch
            {
                BookmarkKind.File => IconKind.File,
                BookmarkKind.Folder => IconKind.Folder,
                BookmarkKind.Email => IconKind.Mail,
                _ => IconKind.Globe
            };
            Icons.Draw(e.Graphics, slot, kind, _theme.Muted, 1.2f);
        }
        TextRenderer.DrawText(e.Graphics, hit.Title, Font, new Rectangle(e.Bounds.Left + 32, e.Bounds.Top + 4, e.Bounds.Width - 40, 22), _theme.Ink, Ui.TextFlags);
        var where = hit.SpaceName + "  ·  " + hit.GroupName + (hit.SubgroupName == null ? "" : "  ·  " + hit.SubgroupName) + "  ·  " + hit.Subtitle;
        TextRenderer.DrawText(e.Graphics, where, _small!, new Rectangle(e.Bounds.Left + 32, e.Bounds.Top + 24, e.Bounds.Width - 40, 18), _theme.Muted, Ui.TextFlags);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _small?.Dispose();
        base.Dispose(disposing);
    }
}

internal readonly record struct TemplatePick(string Id, IReadOnlyList<string> Links);

internal sealed class TemplateForm : Form
{
    private readonly Palette _theme;
    private readonly ListBox _templates;
    private readonly TreeView _tree;
    private bool _silent;

    public TemplatePick? Choice { get; private set; }

    private TemplateForm(Palette theme)
    {
        _theme = theme;
        Text = "Add from template";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(720, 520);
        BackColor = theme.Page;
        Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point);
        AppIcons.Apply(this);
        _templates = new ListBox { Location = new Point(16, 48), Size = new Size(220, 400), BorderStyle = BorderStyle.None, BackColor = theme.Page, ForeColor = theme.Ink };
        _tree = new TreeView { Location = new Point(252, 48), Size = new Size(450, 400), CheckBoxes = true, BorderStyle = BorderStyle.None, BackColor = theme.Page, ForeColor = theme.Ink, ShowLines = false };
        var blurb = new Label { Location = new Point(16, 16), Size = new Size(680, 24), ForeColor = theme.Muted, Text = "Untick anything you don't want, then add the rest to this space." };
        foreach (var template in Templates.All)
            _templates.Items.Add(template);
        _templates.DisplayMember = nameof(Template.Name);
        _templates.SelectedIndexChanged += (_, _) => LoadTemplate();
        _tree.AfterCheck += AfterCheck;
        if (_templates.Items.Count > 0) _templates.SelectedIndex = 0;
        var cancel = new QuietButton { Label = "Cancel", Theme = theme, DialogResult = DialogResult.Cancel, Width = 100, Height = 34, Location = new Point(490, 468) };
        var add = new QuietButton { Label = "Add", Primary = true, Theme = theme, Width = 100, Height = 34, Location = new Point(600, 468) };
        add.Click += (_, _) => Commit();
        Controls.AddRange(new Control[] { blurb, _templates, _tree, cancel, add });
        AcceptButton = add;
        CancelButton = cancel;
    }

    public static TemplatePick? Pick(IWin32Window owner, Palette theme)
    {
        using var form = new TemplateForm(theme);
        return form.ShowDialog(owner) == DialogResult.OK ? form.Choice : null;
    }

    private void LoadTemplate()
    {
        if (_templates.SelectedItem is not Template template) return;
        _silent = true;
        _tree.BeginUpdate();
        _tree.Nodes.Clear();
        foreach (var group in template.Groups)
        {
            var node = _tree.Nodes.Add(group.Name);
            node.Checked = true;
            foreach (var link in group.Links)
            {
                var child = node.Nodes.Add(link.Title);
                child.Tag = link.Id;
                child.Checked = true;
            }
            foreach (var subgroup in group.Subgroups)
            {
                var sub = node.Nodes.Add(subgroup.Name);
                sub.Checked = true;
                foreach (var link in subgroup.Links)
                {
                    var child = sub.Nodes.Add(link.Title);
                    child.Tag = link.Id;
                    child.Checked = true;
                }
            }
            node.Expand();
        }
        _tree.EndUpdate();
        _silent = false;
    }

    private void AfterCheck(object? sender, TreeViewEventArgs e)
    {
        if (_silent || e.Node == null) return;
        _silent = true;
        SetChildren(e.Node, e.Node.Checked);
        _silent = false;
    }

    private static void SetChildren(TreeNode node, bool check)
    {
        foreach (TreeNode child in node.Nodes)
        {
            child.Checked = check;
            SetChildren(child, check);
        }
    }

    private void Commit()
    {
        if (_templates.SelectedItem is not Template template) return;
        var ids = new List<string>();
        void Walk(TreeNode node)
        {
            if (node.Checked && node.Tag is string id) ids.Add(id);
            foreach (TreeNode child in node.Nodes) Walk(child);
        }
        foreach (TreeNode node in _tree.Nodes) Walk(node);
        if (ids.Count == 0)
        {
            Prompts.Tell(this, _theme, "Choose at least one link.");
            return;
        }
        Choice = new TemplatePick(template.Id, ids);
        DialogResult = DialogResult.OK;
    }
}

internal readonly record struct BulkChoice(bool MoveGroups, string? SpaceId, bool MoveBookmarks, string? GroupId, string? SubgroupId, string? NewSubgroupName = null, string? NewGroupName = null);

internal sealed class BulkMoveForm : Form
{
    public BulkChoice? Choice { get; private set; }

    private BulkMoveForm(Palette theme, TabzDocument document, bool anyGroups, bool anyBookmarks)
    {
        Text = "Move";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = theme.Page;
        Font = new Font(theme.Family, 10f, FontStyle.Regular, GraphicsUnit.Point);
        AppIcons.Apply(this);
        var spaceLabel = new Label { Text = "Space", ForeColor = theme.Muted, BackColor = theme.Page };
        var spaces = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        foreach (var space in document.Spaces) spaces.Items.Add(new Opt(space.Id, space.Name));
        var groupLabel = new Label { Text = "Group", ForeColor = theme.Muted, BackColor = theme.Page };
        var dest = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        var name = new TextField(theme, "New group name");
        var subLabel = new Label { Text = "Subgroup", ForeColor = theme.Muted, BackColor = theme.Page };
        var subs = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        void FillGroups()
        {
            var spaceId = (spaces.SelectedItem as Opt)?.Id;
            dest.Items.Clear();
            dest.Items.Add(new Opt("", "New group"));
            var space = document.Spaces.FirstOrDefault(s => s.Id == spaceId);
            if (space != null)
                foreach (var group in space.Groups)
                    dest.Items.Add(new Opt(group.Id, group.Name));
            dest.SelectedIndex = dest.Items.Count > 1 ? 1 : 0;
        }
        spaces.SelectedIndexChanged += (_, _) => FillGroups();
        dest.SelectedIndexChanged += (_, _) =>
        {
            name.Visible = (dest.SelectedItem as Opt)?.Id == "";
            subs.Items.Clear();
            subs.Items.Add(new Opt("", "(No subgroup)"));
            var id = (dest.SelectedItem as Opt)?.Id;
            var group = document.Spaces.SelectMany(s => s.Groups).FirstOrDefault(g => g.Id == id);
            if (group != null)
                foreach (var subgroup in group.Subgroups)
                    subs.Items.Add(new Opt(subgroup.Id, subgroup.Name));
            subs.SelectedIndex = 0;
        };
        if (spaces.Items.Count > 0) spaces.SelectedIndex = 0;
        var cancel = new QuietButton { Label = "Cancel", Theme = theme, DialogResult = DialogResult.Cancel };
        var move = new QuietButton { Label = "Move", Primary = true, Theme = theme };
        move.Click += (_, _) =>
        {
            var groupId = (dest.SelectedItem as Opt)?.Id;
            Choice = new BulkChoice(
                anyGroups,
                (spaces.SelectedItem as Opt)?.Id,
                anyBookmarks || !anyGroups,
                string.IsNullOrEmpty(groupId) ? null : groupId,
                string.IsNullOrEmpty((subs.SelectedItem as Opt)?.Id) ? null : (subs.SelectedItem as Opt)?.Id,
                null,
                string.IsNullOrEmpty(groupId) ? name.Box.Text.Trim() : null);
            if (string.IsNullOrEmpty(groupId) && string.IsNullOrWhiteSpace(name.Box.Text))
            {
                Prompts.Tell(this, theme, "Name the new group.");
                return;
            }
            DialogResult = DialogResult.OK;
        };
        Controls.AddRange(new Control[] { spaceLabel, spaces, groupLabel, dest, name, subLabel, subs, cancel, move });
        AcceptButton = move;
        CancelButton = cancel;
        void Place()
        {
            var scale = Math.Max(1f, DeviceDpi / 96f);
            var width = (int)Math.Round(440 * scale);
            var slots = MoveDialogLayout.Measure(scale, width, name.Visible);
            void Put(Control control, string key)
            {
                var slot = slots.FirstOrDefault(item => item.Name == key);
                if (slot.Name != key) { control.Visible = false; return; }
                control.Visible = true;
                control.Bounds = new Rectangle(slot.Bounds.X, slot.Bounds.Y, slot.Bounds.Width, slot.Bounds.Height);
            }
            Put(spaceLabel, "spaceLabel");
            Put(spaces, "space");
            Put(groupLabel, "groupLabel");
            Put(dest, "group");
            Put(name, "newGroup");
            Put(subLabel, "subLabel");
            Put(subs, "subgroup");
            Put(cancel, "cancel");
            Put(move, "move");
            ClientSize = new Size(width, move.Bottom + (int)Math.Round(16 * scale));
        }
        dest.SelectedIndexChanged += (_, _) => Place();
        Place();
    }

    public static BulkChoice? Pick(IWin32Window owner, Palette theme, TabzDocument document, bool anyGroups, bool anyBookmarks)
    {
        using var form = new BulkMoveForm(theme, document, anyGroups, anyBookmarks);
        return form.ShowDialog(owner) == DialogResult.OK ? form.Choice : null;
    }

    private sealed record Opt(string Id, string Label)
    {
        public override string ToString() => Label;
    }
}
