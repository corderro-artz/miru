using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>A large number on the front page.</summary>
/// <param name="label">What it is.</param>
/// <param name="glyph">The name of its icon in the design system.</param>
public sealed partial class StatTile(string label, string glyph) : ObservableObject
{
    /// <summary>What it is.</summary>
    public string Label { get; } = label;

    /// <summary>The name of its icon in the design system.</summary>
    public string Glyph { get; } = glyph;

    /// <summary>The number, or a dash if there is none.</summary>
    [ObservableProperty]
    public partial string Value { get; private set; } = "–";

    /// <summary>The unit, and what follows it, such as "days 4 hours".</summary>
    [ObservableProperty]
    public partial string Unit { get; private set; } = string.Empty;

    /// <summary>What explains the number.</summary>
    [ObservableProperty]
    public partial string Detail { get; private set; } = string.Empty;

    /// <summary>Shows a value.</summary>
    /// <param name="value">A number with its unit, such as "3 days 4 hours", or null if there is none.</param>
    /// <param name="detail">What explains it.</param>
    public void Show(string? value, string? detail)
    {
        var parts = (value ?? "–").Split(' ', 2);
        (Value, Unit, Detail) = (parts[0], parts.ElementAtOrDefault(1) ?? string.Empty, detail ?? string.Empty);
    }
}
