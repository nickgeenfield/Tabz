namespace Tabz;

public sealed record FontChoice(string Id, string Label, string Category, string PrimaryFamily, string[] Fallbacks);

public static class FontChoices
{
    public const string DefaultId = "segoe";

    public static readonly IReadOnlyList<FontChoice> All = new FontChoice[]
    {
        new("segoe", "Segoe UI", "Sans", "Segoe UI", new[] { "Segoe UI", "Arial", "DejaVu Sans", "Microsoft Sans Serif" }),
        new("calibri", "Calibri", "Sans", "Calibri", new[] { "Calibri", "Segoe UI", "Arial" }),
        new("arial", "Arial", "Sans", "Arial", new[] { "Arial", "Segoe UI", "DejaVu Sans" }),
        new("verdana", "Verdana", "Sans", "Verdana", new[] { "Verdana", "Segoe UI", "Arial" }),
        new("candara", "Candara", "Sans", "Candara", new[] { "Candara", "Calibri", "Segoe UI", "Arial" }),
        new("georgia", "Georgia", "Serif", "Georgia", new[] { "Georgia", "Times New Roman", "Times" }),
        new("cambria", "Cambria", "Serif", "Cambria", new[] { "Cambria", "Georgia", "Times New Roman" }),
        new("palatino", "Palatino Linotype", "Serif", "Palatino Linotype", new[] { "Palatino Linotype", "Palatino", "Georgia", "Times New Roman" }),
        new("consolas", "Consolas", "Mono", "Consolas", new[] { "Consolas", "Cascadia Mono", "Courier New", "DejaVu Sans Mono" }),
        new("cascadia", "Cascadia Mono", "Mono", "Cascadia Mono", new[] { "Cascadia Mono", "Cascadia Code", "Consolas", "Courier New" })
    };

    public static FontChoice ById(string? id) =>
        All.FirstOrDefault(f => string.Equals(f.Id, id, StringComparison.OrdinalIgnoreCase)) ?? All[0];
}

public static class PaletteColors
{
    public static readonly string[] Dots = ["blue", "red", "green", "yellow", "purple", "orange", "amber", "rose", "neutral"];
    public static readonly string[] Highlights = ["blue", "red", "green", "yellow", "purple", "orange", "amber", "rose"];
    public static readonly string[] GroupSwatches = ["blue", "red", "green", "yellow", "purple", "orange"];

    public static bool IsDot(string? value) =>
        value != null && Dots.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase);

    public static bool IsHighlight(string? value) =>
        value != null && Highlights.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase);

    public static string NormalizeDot(string? value) =>
        IsDot(value) ? value!.Trim().ToLowerInvariant() : "neutral";

    public static string? NormalizeHighlight(string? value) =>
        IsHighlight(value) ? value!.Trim().ToLowerInvariant() : null;

    public static string Label(string? value) => (value ?? "").ToLowerInvariant() switch
    {
        "blue" => "Blue",
        "red" => "Red",
        "green" => "Green",
        "yellow" => "Yellow",
        "purple" => "Purple",
        "orange" => "Orange",
        "amber" => "Amber",
        "rose" => "Rose",
        "neutral" => "Neutral",
        _ => "None"
    };
}
