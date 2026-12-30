using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>An entry of a sidebar.</summary>
/// <param name="group">The heading it is listed under.</param>
/// <param name="glyph">The name of its glyph in the design system.</param>
/// <param name="name">The name.</param>
public abstract partial class NavItem(string group, string glyph, string name) : ObservableObject
{
    /// <summary>The heading it is listed under.</summary>
    public string Group { get; } = group;

    /// <summary>The name of its glyph in the design system.</summary>
    public string Glyph { get; } = glyph;

    /// <summary>The name.</summary>
    public string Name { get; } = name;

    /// <summary>The shortest useful answer, shown beside the name.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SidebarDetail))]
    public partial string Summary { get; set; } = string.Empty;

    /// <summary>Compact secondary text for the navigation row.</summary>
    public virtual string SidebarDetail => Summary;

    /// <summary>What a search finds it by, besides its name.</summary>
    protected abstract IEnumerable<string> Keywords { get; }

    /// <summary>Checks whether a search finds the entry.</summary>
    /// <param name="query">What the user typed.</param>
    /// <returns>Whether it is found.</returns>
    public bool Matches(string query) => query.Trim() is not { Length: > 0 } text
        || Keywords.Prepend(Name).Any(word => word.Contains(text, StringComparison.CurrentCultureIgnoreCase));
}
