using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Tabz;

public sealed class ImportedBookmark
{
    public string Title { get; set; } = "";
    public BookmarkKind Kind { get; set; } = BookmarkKind.Web;
    public string Url { get; set; } = "";
    public string Path { get; set; } = "";
    public string EmailTo { get; set; } = "";
    public string EmailSubject { get; set; } = "";
    public string EmailBody { get; set; } = "";
    public string? Highlight { get; set; }
    public bool ShowCopy { get; set; }
}

public sealed class ImportedSubgroup
{
    public string Name { get; set; } = "";
    public string DotColor { get; set; } = "neutral";
    public List<ImportedBookmark> Bookmarks { get; set; } = new();
}

public sealed class ImportedGroup
{
    public string Name { get; set; } = "";
    public List<ImportedBookmark> Bookmarks { get; set; } = new();
    public List<ImportedSubgroup> Subgroups { get; set; } = new();
}

public sealed class ImportedSpace
{
    public string Name { get; set; } = "";
    public List<ImportedGroup> Groups { get; set; } = new();
}

public sealed class NetscapeImport
{
    public bool Structured { get; set; }
    public List<ImportedSpace> Spaces { get; set; } = new();
}

public static class NetscapeBookmarks
{
    private static readonly Regex Tokens = new(
        @"<!--.*?-->|<DT\b[^>]*>|<DL\b[^>]*>|</DL\s*>|<H3\b([^>]*)>(.*?)</H3\s*>|<A\b([^>]*)>(.*?)</A\s*>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex Attributes = new(
        @"([A-Za-z_:][\w:.-]*)\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s""'=<>`]+))",
        RegexOptions.Compiled);

    public static string Export(TabzDocument document)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE NETSCAPE-Bookmark-file-1>");
        sb.AppendLine("<META HTTP-EQUIV=\"Content-Type\" CONTENT=\"text/html; charset=UTF-8\">");
        sb.AppendLine("<TITLE>Bookmarks</TITLE>");
        sb.AppendLine("<H1>Bookmarks</H1>");
        sb.AppendLine("<DL><p>");
        foreach (var space in document.Spaces)
        {
            Folder(sb, 1, "space", space.Name, null);
            foreach (var group in space.Groups)
            {
                Folder(sb, 2, "group", group.Name, null);
                foreach (var bookmark in group.Bookmarks)
                    Link(sb, 3, bookmark);
                foreach (var subgroup in group.Subgroups)
                {
                    Folder(sb, 3, "subgroup", subgroup.Name, subgroup.DotColor);
                    foreach (var bookmark in subgroup.Bookmarks)
                        Link(sb, 4, bookmark);
                    EndFolder(sb, 3);
                }
                EndFolder(sb, 2);
            }
            EndFolder(sb, 1);
        }
        sb.AppendLine("</DL><p>");
        return sb.ToString();
    }

    public static NetscapeImport Parse(string? html)
    {
        var root = new RawFolder();
        var stack = new Stack<RawFolder>();
        stack.Push(root);
        RawFolder? pending = null;

        foreach (Match match in Tokens.Matches(html ?? ""))
        {
            var token = match.Value;
            if (token.StartsWith("<!--", StringComparison.Ordinal)) continue;
            if (token.StartsWith("<DT", StringComparison.OrdinalIgnoreCase)) continue;
            if (token.StartsWith("<H3", StringComparison.OrdinalIgnoreCase))
            {
                var folder = new RawFolder
                {
                    Name = WebUtility.HtmlDecode(match.Groups[2].Value).Trim(),
                    Attr = ParseAttrs(match.Groups[1].Value)
                };
                stack.Peek().Folders.Add(folder);
                pending = folder;
            }
            else if (token.StartsWith("<DL", StringComparison.OrdinalIgnoreCase))
            {
                if (pending != null)
                {
                    stack.Push(pending);
                    pending = null;
                }
            }
            else if (token.StartsWith("</DL", StringComparison.OrdinalIgnoreCase))
            {
                if (stack.Count > 1) stack.Pop();
                pending = null;
            }
            else if (token.StartsWith("<A", StringComparison.OrdinalIgnoreCase))
            {
                var attrs = ParseAttrs(match.Groups[3].Value);
                var title = WebUtility.HtmlDecode(match.Groups[4].Value).Trim();
                stack.Peek().Links.Add(new RawLink { Title = title, Attr = attrs });
            }
        }

        return Convert(root);
    }

    public static int Apply(TabzDocument document, NetscapeImport import, string? targetSpaceId)
    {
        var added = 0;
        string? landing = null;
        void Take(Space space, int count)
        {
            added += count;
            if (count > 0 && landing == null) landing = space.Id;
        }

        if (!import.Structured)
        {
            var space = Catalog.FindSpace(document, targetSpaceId) ?? document.Spaces.First(s => s.IsMain);
            space.Folded = false;
            foreach (var group in import.Spaces.SelectMany(s => s.Groups))
                Take(space, MergeGroup(space, group));
            foreach (var group in space.Groups)
            {
                group.Collapsed = false;
                foreach (var subgroup in group.Subgroups)
                    subgroup.Collapsed = false;
            }
            if (landing != null) document.ActiveSpaceId = landing;
            return added;
        }

        foreach (var incoming in import.Spaces)
        {
            var space = MatchSpace(document, incoming.Name);
            if (space == null)
            {
                space = new Space { Id = Ids.New(), Name = string.IsNullOrWhiteSpace(incoming.Name) ? "Imported" : incoming.Name };
                document.Spaces.Add(space);
            }
            foreach (var group in incoming.Groups)
                Take(space, MergeGroup(space, group));
        }
        if (landing != null) document.ActiveSpaceId = landing;
        return added;
    }

    private static Space? MatchSpace(TabzDocument document, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Equals("Main", StringComparison.OrdinalIgnoreCase))
            return document.Spaces.FirstOrDefault(s => s.IsMain);
        return document.Spaces.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private static int MergeGroup(Space space, ImportedGroup incoming)
    {
        var added = 0;
        var name = string.IsNullOrWhiteSpace(incoming.Name) ? "Imported" : incoming.Name;
        var group = space.Groups.FirstOrDefault(g => g.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (group == null)
        {
            group = new Group { Id = Ids.New(), Name = name };
            space.Groups.Add(group);
        }
        group.Collapsed = false;
        space.Folded = false;
        foreach (var bookmark in incoming.Bookmarks)
            if (AddBookmark(group.Bookmarks, bookmark)) added++;
        foreach (var subgroup in incoming.Subgroups)
        {
            var subName = string.IsNullOrWhiteSpace(subgroup.Name) ? "Subgroup" : subgroup.Name;
            var dest = group.Subgroups.FirstOrDefault(s => s.Name.Equals(subName, StringComparison.OrdinalIgnoreCase));
            if (dest == null)
            {
                dest = new Subgroup
                {
                    Id = Ids.New(),
                    Name = subName,
                    DotColor = PaletteColors.NormalizeDot(subgroup.DotColor)
                };
                group.Subgroups.Add(dest);
            }
            else if (dest.DotColor == "neutral" && PaletteColors.NormalizeDot(subgroup.DotColor) != "neutral")
            {
                dest.DotColor = PaletteColors.NormalizeDot(subgroup.DotColor);
            }
            dest.Collapsed = false;
            foreach (var bookmark in subgroup.Bookmarks)
                if (AddBookmark(dest.Bookmarks, bookmark)) added++;
        }
        return added;
    }

    private static bool AddBookmark(List<Bookmark> list, ImportedBookmark source)
    {
        var bookmark = ToLive(source);
        if (bookmark == null) return false;
        if (list.Any(existing => SameTarget(existing, bookmark))) return false;
        list.Add(bookmark);
        return true;
    }

    private static Bookmark? ToLive(ImportedBookmark source)
    {
        var draft = new Bookmark
        {
            Id = Ids.New(),
            Title = string.IsNullOrWhiteSpace(source.Title) ? "Untitled" : source.Title,
            Kind = source.Kind,
            Url = source.Url,
            Path = source.Path,
            EmailTo = source.EmailTo,
            EmailSubject = source.EmailSubject,
            EmailBody = source.EmailBody,
            Highlight = source.Highlight,
            ShowCopyButton = source.ShowCopy
        };
        if (BookmarkRules.Validate(draft) != null) return null;
        return draft;
    }

    private static bool SameTarget(Bookmark left, Bookmark right)
    {
        if (left.Kind != right.Kind) return false;
        return left.Kind switch
        {
            BookmarkKind.Web => string.Equals(left.Url, right.Url, StringComparison.OrdinalIgnoreCase),
            BookmarkKind.Email => string.Equals(left.EmailTo, right.EmailTo, StringComparison.OrdinalIgnoreCase),
            _ => string.Equals(left.Path, right.Path, StringComparison.OrdinalIgnoreCase)
        };
    }

    private static NetscapeImport Convert(RawFolder root)
    {
        var import = new NetscapeImport { Structured = AnyKind(root, "space") };
        if (import.Structured)
        {
            foreach (var folder in root.Folders)
            {
                if (Kind(folder) == "group")
                {
                    var loose = new ImportedSpace { Name = "Main" };
                    loose.Groups.Add(ToStructuredGroup(folder));
                    import.Spaces.Add(loose);
                    continue;
                }
                var space = new ImportedSpace { Name = folder.Name };
                if (folder.Links.Count > 0)
                {
                    var bucket = new ImportedGroup { Name = "Imported" };
                    bucket.Bookmarks.AddRange(folder.Links.Select(ToImported).Where(b => b != null)!);
                    space.Groups.Add(bucket);
                }
                foreach (var child in folder.Folders)
                    space.Groups.Add(ToStructuredGroup(child));
                import.Spaces.Add(space);
            }
            return import;
        }

        var generic = new ImportedSpace();
        var rootLinks = root.Links.Select(ToImported).OfType<ImportedBookmark>().ToList();
        foreach (var folder in root.Folders)
            rootLinks.AddRange(AddRootFolder(generic, folder));
        MergeLoose(generic, rootLinks);
        if (generic.Groups.Count > 0)
            import.Spaces.Add(generic);
        return import;
    }

    private static ImportedGroup ToStructuredGroup(RawFolder folder)
    {
        var group = new ImportedGroup { Name = string.IsNullOrWhiteSpace(folder.Name) ? "Imported" : folder.Name };
        group.Bookmarks.AddRange(folder.Links.Select(ToImported).Where(b => b != null)!);
        foreach (var child in folder.Folders)
        {
            var subgroup = new ImportedSubgroup
            {
                Name = string.IsNullOrWhiteSpace(child.Name) ? "Subgroup" : child.Name,
                DotColor = PaletteColors.NormalizeDot(Attr(child, "TABZ_DOT"))
            };
            subgroup.Bookmarks.AddRange(child.Links.Select(ToImported).Where(b => b != null)!);
            foreach (var deep in child.Folders)
                subgroup.Bookmarks.AddRange(AllLinks(deep).Select(ToImported).Where(b => b != null)!);
            group.Subgroups.Add(subgroup);
        }
        return group;
    }

    public static bool IsBarFolder(string? name)
    {
        var key = (name ?? "").Trim().ToLowerInvariant();
        return key is "bookmarks bar" or "bookmarks toolbar"
            or "favorites" or "favourites" or "favorites bar" or "favourites bar"
            or "favorites toolbar" or "favourites toolbar";
    }

    public static bool IsToolbarContainer(string? name)
    {
        var key = (name ?? "").Trim().ToLowerInvariant();
        return IsBarFolder(name) || key is "bookmarks" or "other bookmarks" or "other favorites" or "other favourites"
            or "bookmarks menu" or "links" or "unsorted bookmarks" or "mobile bookmarks";
    }

    private static List<ImportedBookmark> AddRootFolder(ImportedSpace space, RawFolder folder)
    {
        if (IsBarFolder(folder.Name))
        {
            AbsorbBar(space, folder);
            return new List<ImportedBookmark>();
        }
        if (!IsToolbarContainer(folder.Name))
        {
            space.Groups.Add(ToGenericGroup(folder));
            return new List<ImportedBookmark>();
        }

        var loose = folder.Links.Select(ToImported).OfType<ImportedBookmark>().ToList();
        foreach (var child in folder.Folders)
            loose.AddRange(AddRootFolder(space, child));
        return loose;
    }

    private static void AbsorbBar(ImportedSpace space, RawFolder folder)
    {
        var links = folder.Links.Select(ToImported).OfType<ImportedBookmark>().ToList();
        if (links.Count > 0)
        {
            var name = string.IsNullOrWhiteSpace(folder.Name) ? ImportNames.BarGroup : folder.Name.Trim();
            var group = space.Groups.FirstOrDefault(g => g.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (group == null)
            {
                group = new ImportedGroup { Name = name };
                space.Groups.Add(group);
            }
            group.Bookmarks.AddRange(links);
        }
        foreach (var child in folder.Folders)
        {
            if (IsBarFolder(child.Name)) AbsorbBar(space, child);
            else if (IsToolbarContainer(child.Name))
            {
                var nested = child.Links.Select(ToImported).OfType<ImportedBookmark>().ToList();
                if (nested.Count > 0)
                {
                    var bar = space.Groups.FirstOrDefault(g => IsBarFolder(g.Name));
                    if (bar == null)
                    {
                        bar = new ImportedGroup { Name = ImportNames.BarGroup };
                        space.Groups.Insert(0, bar);
                    }
                    bar.Bookmarks.AddRange(nested);
                }
                foreach (var deep in child.Folders)
                    space.Groups.Add(ToGenericGroup(deep));
            }
            else space.Groups.Add(ToGenericGroup(child));
        }
    }

    private static void MergeLoose(ImportedSpace space, List<ImportedBookmark> loose)
    {
        if (loose.Count == 0) return;
        var bar = space.Groups.FirstOrDefault(g => IsBarFolder(g.Name));
        if (bar == null)
        {
            bar = new ImportedGroup { Name = ImportNames.BarGroup };
            space.Groups.Insert(0, bar);
        }
        bar.Bookmarks.InsertRange(0, loose);
    }

    private static ImportedGroup ToGenericGroup(RawFolder folder)
    {
        var group = new ImportedGroup { Name = string.IsNullOrWhiteSpace(folder.Name) ? "Imported" : folder.Name };
        group.Bookmarks.AddRange(folder.Links.Select(ToImported).Where(b => b != null)!);
        foreach (var child in folder.Folders)
            AddGenericSubgroups(group, child, string.IsNullOrWhiteSpace(child.Name) ? "Subgroup" : child.Name);
        return group;
    }

    private static void AddGenericSubgroups(ImportedGroup group, RawFolder folder, string name)
    {
        var links = folder.Links.Select(ToImported).Where(b => b != null).Cast<ImportedBookmark>().ToList();
        if (links.Count > 0 || folder.Folders.Count == 0)
            group.Subgroups.Add(new ImportedSubgroup { Name = name, Bookmarks = links });
        foreach (var child in folder.Folders)
        {
            var childName = string.IsNullOrWhiteSpace(child.Name) ? name : name + " · " + child.Name;
            AddGenericSubgroups(group, child, childName);
        }
    }

    private static IEnumerable<RawLink> AllLinks(RawFolder folder)
    {
        foreach (var link in folder.Links) yield return link;
        foreach (var child in folder.Folders)
            foreach (var link in AllLinks(child)) yield return link;
    }

    private static ImportedBookmark? ToImported(RawLink link)
    {
        var href = AttrValue(link.Attr, "HREF") ?? "";
        var kind = (AttrValue(link.Attr, "TABZ_KIND") ?? "").ToLowerInvariant();
        var title = string.IsNullOrWhiteSpace(link.Title) ? href : link.Title;
        var bookmark = new ImportedBookmark { Title = title };

        if (kind is "file" or "folder")
        {
            bookmark.Kind = kind == "folder" ? BookmarkKind.Folder : BookmarkKind.File;
            bookmark.Path = AttrValue(link.Attr, "TABZ_PATH") ?? "";
            if (string.IsNullOrWhiteSpace(bookmark.Path))
                bookmark.Path = FromFileUri(href);
        }
        else if (kind == "email" || href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
        {
            var parsed = Mailto.Parse(href);
            bookmark.Kind = BookmarkKind.Email;
            bookmark.EmailTo = AttrValue(link.Attr, "TABZ_TO") ?? parsed.To;
            bookmark.EmailSubject = AttrValue(link.Attr, "TABZ_SUBJECT") ?? parsed.Subject;
            bookmark.EmailBody = AttrValue(link.Attr, "TABZ_BODY") ?? parsed.Body;
        }
        else if (href.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            bookmark.Kind = BookmarkKind.File;
            bookmark.Path = AttrValue(link.Attr, "TABZ_PATH") ?? FromFileUri(href);
        }
        else if (href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(href))
        {
            return null;
        }
        else
        {
            bookmark.Kind = BookmarkKind.Web;
            bookmark.Url = href;
        }

        var highlight = AttrValue(link.Attr, "TABZ_HIGHLIGHT");
        if (PaletteColors.IsHighlight(highlight))
            bookmark.Highlight = highlight!.Trim().ToLowerInvariant();
        if (string.Equals(AttrValue(link.Attr, "TABZ_COPY"), "true", StringComparison.OrdinalIgnoreCase))
            bookmark.ShowCopy = true;
        return bookmark;
    }

    private static string FromFileUri(string href)
    {
        if (Uri.TryCreate(href, UriKind.Absolute, out var uri) && uri.IsFile)
            return Uri.UnescapeDataString(uri.LocalPath);
        return href;
    }

    private static bool AnyKind(RawFolder folder, string kind)
    {
        if (string.Equals(Kind(folder), kind, StringComparison.OrdinalIgnoreCase)) return true;
        foreach (var child in folder.Folders)
            if (AnyKind(child, kind)) return true;
        return false;
    }

    private static string Kind(RawFolder folder) => (Attr(folder, "TABZ_KIND") ?? "").ToLowerInvariant();

    private static string? Attr(RawFolder folder, string name) => AttrValue(folder.Attr, name);

    private static string? AttrValue(Dictionary<string, string> attrs, string name) =>
        attrs.TryGetValue(name, out var value) ? value : null;

    private static Dictionary<string, string> ParseAttrs(string raw)
    {
        var attrs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in Attributes.Matches(raw))
        {
            var value = match.Groups[2].Success ? match.Groups[2].Value
                : match.Groups[3].Success ? match.Groups[3].Value
                : match.Groups[4].Value;
            attrs[match.Groups[1].Value] = WebUtility.HtmlDecode(value);
        }
        return attrs;
    }

    private static void Folder(StringBuilder sb, int depth, string kind, string name, string? dot)
    {
        var pad = new string(' ', depth * 2);
        sb.Append(pad).Append("<DT><H3 TABZ_KIND=\"").Append(kind).Append('"');
        if (!string.IsNullOrEmpty(dot))
            sb.Append(" TABZ_DOT=\"").Append(WebUtility.HtmlEncode(dot)).Append('"');
        sb.Append('>').Append(WebUtility.HtmlEncode(name)).AppendLine("</H3>");
        sb.Append(pad).AppendLine("<DL><p>");
    }

    private static void EndFolder(StringBuilder sb, int depth)
    {
        var pad = new string(' ', depth * 2);
        sb.Append(pad).AppendLine("</DL><p>");
    }

    private static void Link(StringBuilder sb, int depth, Bookmark bookmark)
    {
        var pad = new string(' ', depth * 2);
        var href = Href(bookmark);
        sb.Append(pad).Append("<DT><A HREF=\"").Append(WebUtility.HtmlEncode(href)).Append('"');
        sb.Append(" TABZ_KIND=\"").Append(KindName(bookmark.Kind)).Append('"');
        if (bookmark.Kind is BookmarkKind.File or BookmarkKind.Folder)
            sb.Append(" TABZ_PATH=\"").Append(WebUtility.HtmlEncode(bookmark.Path)).Append('"');
        if (bookmark.Kind == BookmarkKind.Email)
        {
            sb.Append(" TABZ_TO=\"").Append(WebUtility.HtmlEncode(bookmark.EmailTo)).Append('"');
            if (!string.IsNullOrEmpty(bookmark.EmailSubject))
                sb.Append(" TABZ_SUBJECT=\"").Append(WebUtility.HtmlEncode(bookmark.EmailSubject)).Append('"');
            if (!string.IsNullOrEmpty(bookmark.EmailBody))
                sb.Append(" TABZ_BODY=\"").Append(WebUtility.HtmlEncode(bookmark.EmailBody)).Append('"');
        }
        if (!string.IsNullOrEmpty(bookmark.Highlight))
            sb.Append(" TABZ_HIGHLIGHT=\"").Append(WebUtility.HtmlEncode(bookmark.Highlight)).Append('"');
        if (bookmark.ShowCopyButton)
            sb.Append(" TABZ_COPY=\"true\"");
        sb.Append('>').Append(WebUtility.HtmlEncode(bookmark.Title)).AppendLine("</A>");
    }

    private static string Href(Bookmark bookmark) => bookmark.Kind switch
    {
        BookmarkKind.Web => bookmark.Url,
        BookmarkKind.Email => Mailto.Build(bookmark.EmailTo, bookmark.EmailSubject, bookmark.EmailBody),
        _ => FileHref(bookmark.Path)
    };

    private static string FileHref(string path)
    {
        var slashed = (path ?? "").Replace('\\', '/');
        if (!slashed.StartsWith('/')) slashed = "/" + slashed;
        return "file://" + slashed.Replace(" ", "%20");
    }

    private static string KindName(BookmarkKind kind) => kind switch
    {
        BookmarkKind.File => "file",
        BookmarkKind.Folder => "folder",
        BookmarkKind.Email => "email",
        _ => "web"
    };

    private sealed class RawFolder
    {
        public string Name { get; set; } = "";
        public Dictionary<string, string> Attr { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public List<RawFolder> Folders { get; } = new();
        public List<RawLink> Links { get; } = new();
    }

    private sealed class RawLink
    {
        public string Title { get; set; } = "";
        public Dictionary<string, string> Attr { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
