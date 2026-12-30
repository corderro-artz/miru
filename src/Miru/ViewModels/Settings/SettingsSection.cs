namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>Settings that belong together.</summary>
/// <param name="number">The number of the section on its page.</param>
/// <param name="title">The name.</param>
/// <param name="help">What the settings have in common.</param>
/// <param name="settings">The settings.</param>
public sealed class SettingsSection(int number, string title, string help, params IReadOnlyList<Setting> settings)
{
    /// <summary>The number of the section on its page.</summary>
    public string Number { get; } = $"{number:00}";

    /// <summary>The name.</summary>
    public string Title { get; } = title;

    /// <summary>What the settings have in common.</summary>
    public string Help { get; } = help;

    /// <summary>The settings.</summary>
    public IReadOnlyList<Setting> Settings { get; } = settings;
}
