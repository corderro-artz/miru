using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.Naming;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>Identifies the system disk only with evidence from both the drive and partition inventory.</summary>
internal static class ComponentCatalog
{
    /// <summary>The model of the drive with a reported boot partition; never assumes the first disk boots.</summary>
    /// <param name="all">Current inventory.</param>
    /// <param name="status">Reason why a type was not read.</param>
    /// <returns>Identified boot drive or a truthful fallback.</returns>
    internal static string SystemDrive(MachineSnapshot all, Func<string, string> status)
    {
        if (all.DiskDrives?.Data is not { Length: > 0 } disks)
        {
            return status("disk");
        }

        if (all.DiskPartitions?.Data is not { } partitions)
        {
            return status("part");
        }

        var index = partitions.FirstOrDefault(part => part is { BootPartition: true, DiskIndex: not null })?.DiskIndex;
        return index != null && disks.FirstOrDefault(disk => disk.Index == index)?.Model?.Trim() is { Length: > 0 } model
            ? PrivateText.Mask(model) : "Unknown";
    }
}
