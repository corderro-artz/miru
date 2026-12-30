using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>A sidebar that can be searched. Hardware and Settings both use it.</summary>
public sealed partial class NavList : ObservableObject
{
    /// <summary>Every entry, also those a search leaves out.</summary>
    private readonly IReadOnlyList<NavItem> _items;

    /// <summary>Lists the entries and opens the first.</summary>
    /// <param name="prompt">What the search field asks for.</param>
    /// <param name="hint">What helps when nothing is found.</param>
    /// <param name="items">The entries, in groups.</param>
    public NavList(string prompt, string hint, IReadOnlyList<NavItem> items)
    {
        (Prompt, Hint, _items, Current) = (prompt, hint, items, items[0]);
        Visible = Find(string.Empty);
        Selected = Current;
    }

    /// <summary>What the search field asks for.</summary>
    public string Prompt { get; }

    /// <summary>What helps when nothing is found.</summary>
    public string Hint { get; }

    /// <summary>What the user typed.</summary>
    [ObservableProperty]
    public partial string Query { get; set; } = string.Empty;

    /// <summary>The entries that the search found.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<NavItem> Visible { get; private set; }

    /// <summary>The highlighted entry, or null when the search left it out.</summary>
    [ObservableProperty]
    public partial NavItem? Selected { get; set; }

    /// <summary>The entry on the page. It stays there while a search leaves it out.</summary>
    [ObservableProperty]
    public partial NavItem Current { get; private set; }

    /// <summary>Whether the search found nothing.</summary>
    public bool IsEmpty => Visible.Count == 0;

    /// <summary>Searches.</summary>
    /// <param name="value">What the user typed.</param>
    partial void OnQueryChanged(string value)
    {
        Visible = Find(value);
        Selected = Visible.Contains(Current) ? Current : null;
    }

    /// <summary>Opens the highlighted entry.</summary>
    /// <param name="value">The entry.</param>
    partial void OnSelectedChanged(NavItem? value) => Current = value ?? Current;

    /// <summary>Finds entries.</summary>
    /// <param name="query">What to look for.</param>
    /// <returns>The entries.</returns>
    private List<NavItem> Find(string query) => [.. _items.Where(item => item.Matches(query))];
}
