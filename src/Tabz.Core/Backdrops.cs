namespace Tabz;

public readonly record struct Rgb(byte R, byte G, byte B);

public static class Backdrops
{
    public static readonly IReadOnlyList<(string Id, string Label, Rgb Color)> Pastels =
    [
        ("paper", "Default white", new Rgb(247, 247, 248)),
        ("linen", "Soft linen", new Rgb(246, 241, 231)),
        ("mist", "Mist blue", new Rgb(231, 238, 245)),
        ("sage", "Sage", new Rgb(230, 239, 232)),
        ("blush", "Blush", new Rgb(248, 232, 232)),
        ("lavender", "Lavender", new Rgb(238, 232, 246)),
        ("buttercream", "Buttercream", new Rgb(251, 246, 228)),
        ("sand", "Warm sand", new Rgb(243, 230, 212)),
        ("charcoal", "Charcoal", new Rgb(36, 38, 43))
    ];

    public static readonly IReadOnlyList<(string Id, string Label, Rgb[] Stops)> Gradients =
    [
        ("dawn", "Dawn", [new Rgb(247, 237, 228), new Rgb(243, 213, 208), new Rgb(231, 238, 246)]),
        ("tide", "Tide", [new Rgb(231, 240, 244), new Rgb(213, 228, 239), new Rgb(236, 242, 244)]),
        ("meadow", "Meadow", [new Rgb(231, 240, 232), new Rgb(244, 241, 228)]),
        ("dusk", "Dusk", [new Rgb(232, 228, 242), new Rgb(246, 232, 238)]),
        ("haze", "Haze", [new Rgb(244, 241, 236), new Rgb(228, 234, 242)])
    ];

    public static bool IsPastel(string? id) =>
        id != null && Pastels.Any(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static bool IsGradient(string? id) =>
        id != null && Gradients.Any(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static string? NormalizePastel(string? id) =>
        Pastels.FirstOrDefault(p => p.Id.Equals(id ?? "", StringComparison.OrdinalIgnoreCase)).Id;

    public static string? NormalizeGradient(string? id) =>
        Gradients.FirstOrDefault(p => p.Id.Equals(id ?? "", StringComparison.OrdinalIgnoreCase)).Id;

    public static bool TryPastel(string? id, out Rgb color)
    {
        foreach (var pastel in Pastels)
        {
            if (pastel.Id.Equals(id ?? "", StringComparison.OrdinalIgnoreCase))
            {
                color = pastel.Color;
                return true;
            }
        }
        color = default;
        return false;
    }

    public static bool TryGradient(string? id, out Rgb[] stops)
    {
        foreach (var gradient in Gradients)
        {
            if (gradient.Id.Equals(id ?? "", StringComparison.OrdinalIgnoreCase))
            {
                stops = gradient.Stops;
                return true;
            }
        }
        stops = [];
        return false;
    }
}
