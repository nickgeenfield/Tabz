namespace Tabz;

public sealed class TemplateLink
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Url { get; init; }
}

public sealed class TemplateSubgroup
{
    public required string Name { get; init; }
    public required string DotColor { get; init; }
    public required IReadOnlyList<TemplateLink> Links { get; init; }
}

public sealed class TemplateGroup
{
    public required string Name { get; init; }
    public IReadOnlyList<TemplateLink> Links { get; init; } = Array.Empty<TemplateLink>();
    public IReadOnlyList<TemplateSubgroup> Subgroups { get; init; } = Array.Empty<TemplateSubgroup>();
}

public sealed class Template
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required IReadOnlyList<TemplateGroup> Groups { get; init; }

    public IEnumerable<TemplateLink> Links()
    {
        foreach (var group in Groups)
        {
            foreach (var link in group.Links) yield return link;
            foreach (var subgroup in group.Subgroups)
                foreach (var link in subgroup.Links) yield return link;
        }
    }
}

public static class Templates
{
    public static IReadOnlyList<Template> All { get; } = Build();

    public static Template? ById(string? id) =>
        All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));

    public static string? Check(TabzDocument document, string templateId, IReadOnlyCollection<string> enabledIds, string spaceId)
    {
        var template = ById(templateId);
        if (template == null) return "That template is not available.";
        if (Catalog.FindSpace(document, spaceId) == null) return "Choose a space first.";
        var known = template.Links().Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        if (!enabledIds.Any(known.Contains)) return "Choose at least one link.";
        return null;
    }

    public static int Apply(TabzDocument document, string templateId, IReadOnlyCollection<string> enabledIds, string spaceId)
    {
        var template = ById(templateId);
        var space = Catalog.FindSpace(document, spaceId);
        if (template == null || space == null) return 0;
        var enabled = enabledIds.ToHashSet(StringComparer.Ordinal);
        var added = 0;
        foreach (var group in template.Groups)
        {
            var direct = group.Links.Where(l => enabled.Contains(l.Id)).ToList();
            var subs = group.Subgroups
                .Select(s => (Sub: s, Links: s.Links.Where(l => enabled.Contains(l.Id)).ToList()))
                .Where(x => x.Links.Count > 0)
                .ToList();
            if (direct.Count == 0 && subs.Count == 0) continue;

            var dest = space.Groups.FirstOrDefault(g => g.Name.Equals(group.Name, StringComparison.OrdinalIgnoreCase));
            Group? created = null;
            if (dest == null)
            {
                created = new Group { Id = Ids.New(), Name = group.Name };
                dest = created;
            }

            var before = added;
            foreach (var link in direct)
                if (AddLink(dest.Bookmarks, link)) added++;
            foreach (var (sub, links) in subs)
            {
                var subgroup = dest.Subgroups.FirstOrDefault(s => s.Name.Equals(sub.Name, StringComparison.OrdinalIgnoreCase));
                Subgroup? createdSub = null;
                if (subgroup == null)
                {
                    createdSub = new Subgroup
                    {
                        Id = Ids.New(),
                        Name = sub.Name,
                        DotColor = PaletteColors.NormalizeDot(sub.DotColor)
                    };
                    subgroup = createdSub;
                }
                else if (subgroup.DotColor == "neutral")
                {
                    subgroup.DotColor = PaletteColors.NormalizeDot(sub.DotColor);
                }

                var subBefore = added;
                foreach (var link in links)
                    if (AddLink(subgroup.Bookmarks, link)) added++;
                if (createdSub != null && added > subBefore)
                    dest.Subgroups.Add(createdSub);
            }

            if (created != null && added > before)
                space.Groups.Add(created);
        }
        return added;
    }

    private static bool AddLink(List<Bookmark> list, TemplateLink link)
    {
        var draft = new Bookmark { Title = link.Title, Kind = BookmarkKind.Web, Url = link.Url };
        if (BookmarkRules.Validate(draft) != null) return false;
        if (list.Any(b => b.Kind == BookmarkKind.Web && string.Equals(b.Url, draft.Url, StringComparison.OrdinalIgnoreCase)))
            return false;
        list.Add(draft);
        return true;
    }

    private static List<Template> Build()
    {
        TemplateLink L(string id, string title, string url) => new() { Id = id, Title = title, Url = url };
        TemplateSubgroup S(string name, string dot, params TemplateLink[] links) =>
            new() { Name = name, DotColor = dot, Links = links };
        TemplateGroup G(string name, TemplateSubgroup[] subs, params TemplateLink[] links) =>
            new() { Name = name, Subgroups = subs, Links = links };

        return new List<Template>
        {
            new()
            {
                Id = "everyday",
                Name = "Everyday Essentials",
                Description = "Mail, reading, weather, and the stores a normal day actually opens.",
                Groups = new TemplateGroup[]
                {
                    G("Personal Accounts", new[]
                    {
                        S("Google", "blue",
                            L("everyday.gmail", "Gmail", "https://mail.google.com"),
                            L("everyday.calendar", "Google Calendar", "https://calendar.google.com"),
                            L("everyday.drive", "Google Drive", "https://drive.google.com"),
                            L("everyday.photos", "Google Photos", "https://photos.google.com")),
                        S("Apple", "neutral",
                            L("everyday.icloud", "iCloud", "https://www.icloud.com")),
                        S("General", "neutral",
                            L("everyday.outlook", "Outlook", "https://outlook.live.com"),
                            L("everyday.proton", "Proton Mail", "https://mail.proton.me"))
                    }),
                    G("Social Media", new[]
                    {
                        S("Feeds", "green",
                            L("everyday.instagram", "Instagram", "https://www.instagram.com"),
                            L("everyday.facebook", "Facebook", "https://www.facebook.com"),
                            L("everyday.x", "X", "https://x.com"),
                            L("everyday.bluesky", "Bluesky", "https://bsky.app")),
                        S("Communities", "rose",
                            L("everyday.reddit", "Reddit", "https://www.reddit.com"))
                    }),
                    G("Daily Essentials", new[]
                    {
                        S("Search & Translate", "neutral",
                            L("everyday.google", "Google Search", "https://www.google.com"),
                            L("everyday.ddg", "DuckDuckGo", "https://duckduckgo.com"),
                            L("everyday.translate", "Google Translate", "https://translate.google.com")),
                        S("Weather & Time", "blue",
                            L("everyday.weather", "Weather.com", "https://weather.com"))
                    }),
                    G("News & Reading", new[]
                    {
                        S("Reuters", "amber",
                            L("everyday.ap", "AP News", "https://apnews.com"),
                            L("everyday.bbc", "BBC News", "https://www.bbc.com/news"),
                            L("everyday.cnn", "CNN", "https://www.cnn.com"),
                            L("everyday.guardian", "The Guardian", "https://www.theguardian.com"))
                    }),
                    G("Shopping", new[]
                    {
                        S("Everyday Stores", "amber",
                            L("everyday.amazon", "Amazon", "https://www.amazon.com"),
                            L("everyday.target", "Target", "https://www.target.com"))
                    }),
                    G("Money & Planning", new[]
                    {
                        S("Pay & Transfer", "green",
                            L("everyday.wise", "Wise", "https://wise.com"),
                            L("everyday.paypal", "PayPal", "https://www.paypal.com"))
                    })
                }
            },
            new()
            {
                Id = "work",
                Name = "Work",
                Description = "Inbox, chat, and the documents a working day keeps coming back to.",
                Groups = new TemplateGroup[]
                {
                    G("Communication", new[]
                    {
                        S("Mail", "blue",
                            L("work.gmail", "Gmail", "https://mail.google.com"),
                            L("work.outlook", "Outlook", "https://outlook.office.com")),
                        S("Chat", "purple",
                            L("work.slack", "Slack", "https://slack.com"),
                            L("work.teams", "Microsoft Teams", "https://teams.microsoft.com"))
                    }),
                    G("Documents", new[]
                    {
                        S("Files", "green",
                            L("work.drive", "Google Drive", "https://drive.google.com"),
                            L("work.dropbox", "Dropbox", "https://www.dropbox.com"),
                            L("work.notion", "Notion", "https://www.notion.so"))
                    }),
                    G("Planning", new[]
                    {
                        S("Calendar", "amber",
                            L("work.calendar", "Google Calendar", "https://calendar.google.com"))
                    })
                }
            },
            new()
            {
                Id = "news",
                Name = "News & Reading",
                Description = "Wire services, papers, and a short shelf of technology reading.",
                Groups = new TemplateGroup[]
                {
                    G("World", new[]
                    {
                        S("Wire", "amber",
                            L("news.reuters", "Reuters", "https://www.reuters.com"),
                            L("news.ap", "AP News", "https://apnews.com"),
                            L("news.bbc", "BBC News", "https://www.bbc.com/news")),
                        S("Papers", "blue",
                            L("news.guardian", "The Guardian", "https://www.theguardian.com"),
                            L("news.nyt", "The New York Times", "https://www.nytimes.com"))
                    }),
                    G("Technology", new[]
                    {
                        S("Tech", "purple",
                            L("news.verge", "The Verge", "https://www.theverge.com"),
                            L("news.ars", "Ars Technica", "https://arstechnica.com"))
                    })
                }
            }
        };
    }
}
