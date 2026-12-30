using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>A setting with one of a few values.</summary>
/// <param name="title">What the setting does.</param>
/// <param name="help">What the user should know about it.</param>
/// <param name="options">The values.</param>
/// <param name="selected">The value that Miru starts with.</param>
/// <param name="key">The name in the settings file. The compiler fills in the name of the property that holds the setting.</param>
public sealed partial class ChoiceSetting(string title, string help, IReadOnlyList<string> options, string selected, [CallerMemberName] string key = "")
    : Setting(title, help, key)
{
    /// <summary>The value that Miru starts with.</summary>
    private readonly string _default = selected;

    /// <summary>The values.</summary>
    public IReadOnlyList<string> Options { get; } = options;

    /// <summary>The chosen value.</summary>
    [ObservableProperty]
    public partial string Selected { get; set; } = selected;

    /// <inheritdoc />
    public override IEnumerable<string> Keywords => base.Keywords.Concat(Options);

    /// <inheritdoc />
    public override void Reset() => Selected = _default;

    /// <inheritdoc />
    public override JsonNode? Save() => Selected == _default ? null : JsonValue.Create(Selected);

    /// <inheritdoc />
    public override void Load(JsonNode saved) => Selected = Read(saved, Options, Selected);
}
