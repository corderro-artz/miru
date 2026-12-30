using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>An alert that is sent above a limit.</summary>
/// <param name="title">What is watched.</param>
/// <param name="help">What the user should know about it.</param>
/// <param name="limit">The limit that Miru starts with, in percent.</param>
/// <param name="isOn">Whether Miru starts with the alert on.</param>
/// <param name="key">The name in the settings file. The compiler fills in the name of the property that holds the setting.</param>
public sealed partial class LimitSetting(string title, string help, int limit, bool isOn, [CallerMemberName] string key = "") : Setting(title, help, key)
{
    /// <summary>The values that Miru starts with.</summary>
    private readonly (int Limit, bool IsOn) _default = (limit, isOn);

    /// <summary>The limits, in percent.</summary>
    public IReadOnlyList<int> Options { get; } = [70, 75, 80, 85, 90, 95];

    /// <summary>The chosen limit, in percent.</summary>
    [ObservableProperty]
    public partial int Limit { get; set; } = limit;

    /// <summary>Whether the alert is on.</summary>
    [ObservableProperty]
    public partial bool IsOn { get; set; } = isOn;

    /// <summary>Checks a value.</summary>
    /// <param name="value">The value in percent, or null if there is none.</param>
    /// <returns>Whether the alert is on and the value is above the limit.</returns>
    public bool IsOver(double? value) => IsOn && value > Limit;

    /// <inheritdoc />
    public override void Reset() => (Limit, IsOn) = _default;

    /// <inheritdoc />
    public override JsonNode? Save() => (Limit, IsOn) == _default ? null : new JsonObject { [nameof(Limit)] = Limit, [nameof(IsOn)] = IsOn };

    /// <inheritdoc />
    public override void Load(JsonNode saved)
    {
        var values = saved as JsonObject;
        (Limit, IsOn) = (Read(values?[nameof(Limit)], Options, Limit), Read(values?[nameof(IsOn)], IsOn));
    }
}
