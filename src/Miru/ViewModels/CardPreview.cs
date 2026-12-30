using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>Chooses a few public, source-backed facts for a hardware card. Details keep all fields.</summary>
internal static class CardPreview
{
    /// <summary>Reads by semantic label, so missing values never borrow data from another device.</summary>
    /// <param name="id">Hardware category.</param>
    /// <param name="type">The privacy policy of this category.</param>
    /// <param name="item">Selected device.</param>
    /// <param name="settings">Current field-visibility preferences.</param>
    /// <returns>At most three permitted facts.</returns>
    internal static IEnumerable<ValueRow> Read(string id, SnapshotTypes type, HardwareItem? item, AppSettings settings)
    {
        if (item is null)
        {
            yield break;
        }

        string[] labels = id switch
        {
            "cpu" => ["Cores", "Logical processors", "Maximum clock", "Architecture"],
            "ram" => ["Size", "Type", "Running at", "Maker"],
            "gpu" => ["Graphics memory", "Maker", "Driver version", "Processor"],
            "mon" => ["Active mode", "Nominal refresh", "Primary", "Connector", "Active", "Maker", "Type"],
            "disk" => ["Size", "Connection", "Firmware", "Partitions"],
            "net" => ["Connection", "State", "Speed", "Type"],
            "board" => ["Maker", "Revision", "Product", "Name"],
            _ => [],
        };
        var values = item.Shared.Concat(settings.ShowSystemValues.IsOn ? item.SystemOnly : []);
        var count = 0;
        foreach (var label in labels)
        {
            if (values.FirstOrDefault(v => !v.IsPrivate && v.Label == label) is { } fact)
            {
                yield return new(label, settings.Show(fact, type));
                if (++count == 3)
                {
                    yield break;
                }
            }
            else if (id == "mon" && label == "Active mode")
            {
                yield return new(label, "Not reported");
                count++;
            }
        }
    }
}
