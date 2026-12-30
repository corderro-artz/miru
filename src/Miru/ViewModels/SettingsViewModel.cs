using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>The settings: a list that can be searched, and one page.</summary>
/// <param name="settings">The settings.</param>
public sealed class SettingsViewModel(AppSettings settings)
{
    /// <summary>The pages.</summary>
    public NavList Nav { get; } = new("Search settings", "Try a word such as battery or theme.", settings.Pages);
}
