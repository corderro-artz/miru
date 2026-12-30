using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>All hardware: a list that can be searched, and the values of one kind.</summary>
public sealed class HardwareViewModel
{
    /// <summary>Creates a page for every kind of hardware.</summary>
    /// <param name="settings">The settings.</param>
    /// <param name="readAsAdministrator">Reads some types with administrator rights.</param>
    public HardwareViewModel(AppSettings settings, Func<SnapshotTypes, Task> readAsAdministrator)
    {
        Pages = [.. HardwareCatalog.Types.Select((type, i) => new HardwarePage(i + 1, type, settings, readAsAdministrator))];
        Nav = new("Search all values", "Try a maker, a model or the name of a value.", Pages);
    }

    /// <summary>The pages.</summary>
    public IReadOnlyList<HardwarePage> Pages { get; }

    /// <summary>The sidebar.</summary>
    public NavList Nav { get; }

    /// <summary>Opens a page.</summary>
    /// <param name="page">The page.</param>
    public void Open(HardwarePage page)
    {
        Nav.Query = string.Empty;
        Nav.Selected = page;
    }

    /// <summary>Shows a new reading.</summary>
    /// <param name="next">What was read now.</param>
    public void Show(MachineSnapshot next)
    {
        foreach (var page in Pages)
        {
            page.Show(next);
        }
    }
}
