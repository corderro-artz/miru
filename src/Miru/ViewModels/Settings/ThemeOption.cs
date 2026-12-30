namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>A theme that can be chosen.</summary>
/// <param name="Name">The name.</param>
/// <param name="Glyph">The name of its glyph in the design system.</param>
public sealed record ThemeOption(string Name, string Glyph);
