using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>A setting that is on or off.</summary>
/// <param name="title">What the setting does.</param>
/// <param name="help">What the user should know about it.</param>
/// <param name="isOn">The value that Miru starts with.</param>
/// <param name="key">The name in the settings file. The compiler fills in the name of the property that holds the setting.</param>
public sealed partial class SwitchSetting(string title, string help, bool isOn, [CallerMemberName] string key = "") : Setting(title, help, key)
{
    /// <summary>The value that Miru starts with.</summary>
    private readonly bool _default = isOn;

    /// <summary>Whether it is on.</summary>
    [ObservableProperty]
    public partial bool IsOn { get; set; } = isOn;

    /// <inheritdoc />
    public override void Reset() => IsOn = _default;

    /// <inheritdoc />
    public override JsonNode? Save() => IsOn == _default ? null : JsonValue.Create(IsOn);

    /// <inheritdoc />
    public override void Load(JsonNode saved) => IsOn = Read(saved, IsOn);
}
