namespace Vaporsoft.Miru.Models;

/// <summary>How full a volume is.</summary>
/// <param name="Name">The drive letter or mount point.</param>
/// <param name="Size">The size with its unit.</param>
/// <param name="FileSystem">The file system.</param>
/// <param name="Used">The used share, in percent.</param>
/// <param name="Free">The free space with its unit.</param>
public sealed record VolumeUse(string Name, string Size, string FileSystem, double Used, string Free)
{
    /// <summary>Reads the volumes that hold the files of the user.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The volumes in the order of their names, without those that the system keeps for itself.</returns>
    public static IReadOnlyList<VolumeUse> Read(MachineSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return [.. (snapshot.Volumes?.Data ?? []).Where(volume => volume is { Capacity: > 0, FreeSpace: not null } && !IsHidden(volume)).Select(volume => new VolumeUse(
            volume.DriveLetter ?? volume.Name ?? string.Empty,
            Display.Bytes(volume.Capacity)!,
            volume.FileSystem ?? string.Empty,
            Math.Round(100 - (100.0 * volume.FreeSpace!.Value / volume.Capacity!.Value)),
            Display.Bytes(volume.FreeSpace)!)).OrderBy(volume => volume.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>Checks whether Windows keeps a volume for itself. Such a volume has no letter or folder.</summary>
    /// <param name="volume">The volume.</param>
    /// <returns>Whether it is hidden.</returns>
    public static bool IsHidden(VolumeSnapshot volume) => volume?.Name?.StartsWith(@"\\?\", StringComparison.Ordinal) ?? true;
}
