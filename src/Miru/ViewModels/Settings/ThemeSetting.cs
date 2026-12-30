using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>Light, dark, or the theme of the system.</summary>
public sealed partial class ThemeSetting() : Setting("Theme", "System follows the theme of this computer.", nameof(AppSettings.Theme))
{
    /// <summary>The value that Miru starts with, and that follows the system.</summary>
    public const string System = "System";

    /// <summary>The themes.</summary>
    public IReadOnlyList<ThemeOption> Options { get; } =
        [new("Light", "sun"), new("Dark", "moon"), new(System, "monitor")];

    /// <summary>The name of the chosen theme.</summary>
    [ObservableProperty]
    public partial string Selected { get; set; } = System;

    /// <inheritdoc />
    public override IEnumerable<string> Keywords => base.Keywords.Concat(Options.Select(option => option.Name));

    /// <inheritdoc />
    public override void Reset() => Selected = System;

    /// <inheritdoc />
    public override JsonNode? Save() => Selected == System ? null : JsonValue.Create(Selected);

    /// <inheritdoc />
    public override void Load(JsonNode saved) => Selected = Read(saved, Options.Select(option => option.Name), Selected);
}
