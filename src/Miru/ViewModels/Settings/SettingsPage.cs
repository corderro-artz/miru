using CommunityToolkit.Mvvm.Input;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>One page of the settings.</summary>
public sealed partial class SettingsPage : NavItem
{
    /// <summary>Creates a page.</summary>
    /// <param name="number">The number of the page, for its document id.</param>
    /// <param name="group">The heading it is listed under.</param>
    /// <param name="glyph">The name of its glyph in the design system.</param>
    /// <param name="name">The name.</param>
    /// <param name="help">What the page is for.</param>
    /// <param name="summarize">Makes the shortest useful answer for the sidebar.</param>
    /// <param name="sections">The sections.</param>
    public SettingsPage(
        int number, string group, string glyph, string name, string help, Func<string> summarize, params IReadOnlyList<SettingsSection> sections)
        : base(group, glyph, name)
    {
        (DocumentId, Help, Sections, Summary) = ($"MI-ST-{number:00}", help, sections, summarize());
        foreach (var setting in sections.SelectMany(section => section.Settings))
        {
            setting.PropertyChanged += (_, _) => Summary = summarize();
            CanReset |= setting is not FactSetting;
        }
    }

    /// <summary>The document id.</summary>
    public string DocumentId { get; }

    /// <summary>What the page is for.</summary>
    public string Help { get; }

    /// <summary>The sections.</summary>
    public IReadOnlyList<SettingsSection> Sections { get; }

    /// <summary>Whether the page has anything to change.</summary>
    public bool CanReset { get; }

    /// <inheritdoc />
    protected override IEnumerable<string> Keywords => Sections.SelectMany(section => section.Settings).SelectMany(setting => setting.Keywords);

    /// <summary>Goes back to the values that Miru starts with, on this page only.</summary>
    [RelayCommand]
    private void Reset()
    {
        foreach (var setting in Sections.SelectMany(section => section.Settings))
        {
            setting.Reset();
        }
    }
}
