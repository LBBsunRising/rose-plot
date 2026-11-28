using RoseChartStudio.Core.Models;

namespace RoseChartStudio.Core.Palettes;

public sealed class PaletteEdits
{
    public Dictionary<int, string> Slots { get; set; } = new();
    public Dictionary<string, string> Categories { get; set; } = new(StringComparer.Ordinal);
}

/// <summary>Personal edits shared by charts that use the same built-in palette.</summary>
public sealed class PalettePreferences
{
    public Dictionary<string, PaletteEdits> Palettes { get; set; } = new(StringComparer.Ordinal);
    public List<string> RecentColors { get; set; } = new();

    public void Remember(string color)
    {
        var hex = ColorMath.NormalizeHex(color);
        RecentColors.RemoveAll(value => string.Equals(value, hex, StringComparison.OrdinalIgnoreCase));
        RecentColors.Insert(0, hex);
        if (RecentColors.Count > 12)
            RecentColors.RemoveRange(12, RecentColors.Count - 12);
    }

    public PaletteEdits Edit(string paletteId)
    {
        if (!Palettes.TryGetValue(paletteId, out var edits))
        {
            edits = new PaletteEdits();
            Palettes[paletteId] = edits;
        }
        return edits;
    }

    public Palette Apply(Palette original)
    {
        if (!Palettes.TryGetValue(original.Id, out var edits))
            return original;

        var colors = original.Colors.ToArray();
        var replacements = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (index, value) in edits.Slots)
        {
            if (index < 0 || index >= colors.Length || !ColorMath.IsHexColor(value))
                continue;
            colors[index] = ColorMath.NormalizeHex(value);
            replacements[original.Colors[index]] = colors[index];
        }

        var named = new Dictionary<string, string>(StringComparer.Ordinal);
        if (original.NamedColors is not null)
        {
            foreach (var (label, color) in original.NamedColors)
                named[label] = replacements.GetValueOrDefault(color, color);
        }
        foreach (var (label, value) in edits.Categories)
        {
            if (ColorMath.IsHexColor(value))
                named[label] = ColorMath.NormalizeHex(value);
        }
        return new Palette
        {
            Id = original.Id,
            Name = original.Name,
            Group = original.Group,
            Tags = original.Tags,
            Description = original.Description,
            Colors = colors,
            NamedColors = named,
        };
    }
}
