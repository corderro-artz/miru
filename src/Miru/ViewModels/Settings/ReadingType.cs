using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>One type of snapshot that can be read or left out.</summary>
/// <param name="name">The name.</param>
/// <param name="type">The type in the Akira library.</param>
/// <param name="isOn">Whether Miru starts with it on.</param>
public sealed partial class ReadingType(string name, SnapshotTypes type, bool isOn = true) : ObservableObject
{
    /// <summary>The name.</summary>
    public string Name { get; } = name;

    /// <summary>The type in the Akira library.</summary>
    public SnapshotTypes Type { get; } = type;

    /// <summary>The value that Miru starts with.</summary>
    public bool Default { get; } = isOn;

    /// <summary>Whether it is read.</summary>
    [ObservableProperty]
    public partial bool IsOn { get; set; } = isOn;
}
