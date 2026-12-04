using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tabz;

public static class DocumentJson
{
    public const int CurrentVersion = 2;

    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string Serialize(TabzDocument document) =>
        JsonSerializer.Serialize(document, Options);

    public static TabzDocument Parse(string json)
    {
        var document = JsonSerializer.Deserialize<TabzDocument>(json, Options)
            ?? throw new FormatException("The file was empty.");
        return document;
    }

    public static TabzDocument Clone(TabzDocument document) =>
        Parse(Serialize(document));

    public static void EnsureInvariants(TabzDocument document)
    {
        document.Version = CurrentVersion;
        document.Appearance ??= AppearanceSettings.CreateDefault();
        document.Settings ??= new AppSettings();
        document.Spaces ??= new List<Space>();

        var appearance = document.Appearance;
        appearance.FontId = FontChoices.ById(appearance.FontId).Id;
        if (appearance.ColumnCount < 1) appearance.ColumnCount = 1;
        if (appearance.ColumnCount > 8) appearance.ColumnCount = 8;
        if (appearance.FixedColumnWidth < 160) appearance.FixedColumnWidth = 160;
        if (appearance.FixedColumnWidth > 420) appearance.FixedColumnWidth = 420;
        if (appearance.ColumnGap < 4 || appearance.ColumnGap > 96) appearance.ColumnGap = 16;
        appearance.RowGap = RowMetrics.Normalize(appearance.RowGap);
        appearance.BackgroundPreset = Backdrops.NormalizePastel(appearance.BackgroundPreset);
        appearance.GradientPreset = Backdrops.NormalizeGradient(appearance.GradientPreset);
        if (string.IsNullOrWhiteSpace(appearance.BackgroundImagePath)) appearance.BackgroundImagePath = null;
        else appearance.BackgroundImagePath = appearance.BackgroundImagePath.Trim();

        var settings = document.Settings;
        if (settings.WindowWidth < 640) settings.WindowWidth = 1280;
        if (settings.WindowHeight < 480) settings.WindowHeight = 840;
        if (settings.WindowWidth > 8000) settings.WindowWidth = 8000;
        if (settings.WindowHeight > 8000) settings.WindowHeight = 8000;

        foreach (var space in document.Spaces)
        {
            space.Groups ??= new List<Group>();
            foreach (var group in space.Groups)
            {
                group.Bookmarks ??= new List<Bookmark>();
                group.Subgroups ??= new List<Subgroup>();
                foreach (var bookmark in group.Bookmarks)
                    CleanBookmark(bookmark);
                foreach (var subgroup in group.Subgroups)
                {
                    subgroup.Bookmarks ??= new List<Bookmark>();
                    subgroup.DotColor = PaletteColors.NormalizeDot(subgroup.DotColor);
                    if (string.IsNullOrWhiteSpace(subgroup.Name)) subgroup.Name = "Subgroup";
                    foreach (var bookmark in subgroup.Bookmarks)
                        CleanBookmark(bookmark);
                }
                if (string.IsNullOrWhiteSpace(group.Name)) group.Name = "Group";
                group.Color = string.IsNullOrWhiteSpace(group.Color) ? "" : PaletteColors.NormalizeDot(group.Color);
                if (string.IsNullOrWhiteSpace(space.BackgroundImagePath)) space.BackgroundImagePath = null;
            }
            if (string.IsNullOrWhiteSpace(space.Name))
                space.Name = space.IsMain ? "Main" : "Space";
        }

        if (document.Spaces.Count == 0)
        {
            document.Spaces.Add(new Space { Id = Ids.New(), Name = "Main", IsMain = true });
        }

        var mains = document.Spaces.Where(s => s.IsMain).ToList();
        if (mains.Count == 0)
        {
            var named = document.Spaces.FirstOrDefault(s => s.Name.Equals("Main", StringComparison.OrdinalIgnoreCase));
            if (named != null) named.IsMain = true;
            else document.Spaces.Insert(0, new Space { Id = Ids.New(), Name = "Main", IsMain = true });
        }
        else
        {
            for (var i = 1; i < mains.Count; i++)
                mains[i].IsMain = false;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var space in document.Spaces)
        {
            space.Id = Keep(seen, space.Id);
            foreach (var group in space.Groups)
            {
                group.Id = Keep(seen, group.Id);
                foreach (var bookmark in group.Bookmarks)
                    bookmark.Id = Keep(seen, bookmark.Id);
                foreach (var subgroup in group.Subgroups)
                {
                    subgroup.Id = Keep(seen, subgroup.Id);
                    foreach (var bookmark in subgroup.Bookmarks)
                        bookmark.Id = Keep(seen, bookmark.Id);
                }
            }
        }

        if (document.Spaces.All(s => s.Id != document.ActiveSpaceId))
            document.ActiveSpaceId = document.Spaces.First(s => s.IsMain).Id;

        foreach (var space in document.Spaces)
        {
            if (space.Groups.Count == 0)
                space.Folded = false;
        }
    }

    private static void CleanBookmark(Bookmark bookmark)
    {
        bookmark.Title = (bookmark.Title ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (bookmark.Title.Length == 0) bookmark.Title = "Untitled";
        bookmark.Url ??= "";
        bookmark.Path ??= "";
        bookmark.EmailTo ??= "";
        bookmark.EmailSubject ??= "";
        bookmark.EmailBody ??= "";
        bookmark.Highlight = PaletteColors.NormalizeHighlight(bookmark.Highlight);
    }

    private static string Keep(HashSet<string> seen, string? id)
    {
        if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
        {
            id = Ids.New();
            seen.Add(id);
        }
        return id;
    }
}
