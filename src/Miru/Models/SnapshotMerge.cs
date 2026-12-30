namespace Vaporsoft.Miru.Models;

/// <summary>Puts snapshots of different types together, because Miru reads each category at its own interval.</summary>
public static class SnapshotMerge
{
    /// <summary>Takes each type from the newest snapshot that contains it.</summary>
    /// <param name="last">What was read before.</param>
    /// <param name="next">What was read now.</param>
    /// <param name="types">The types to keep. The others are left out, because the user turned them off.</param>
    /// <returns>The latest result of each type.</returns>
    public static MachineSnapshot Combine(MachineSnapshot last, MachineSnapshot next, SnapshotTypes types)
    {
        ArgumentNullException.ThrowIfNull(last);
        ArgumentNullException.ThrowIfNull(next);
        return new()
        {
            AkiraVersion = next.AkiraVersion ?? last.AkiraVersion,
            MachineName = next.MachineName ?? last.MachineName,
            CollectedAtUtc = next.CollectedAtUtc == default ? last.CollectedAtUtc : next.CollectedAtUtc,
            Bios = Latest(SnapshotTypes.Bios, all => all.Bios),
            BaseBoard = Latest(SnapshotTypes.BaseBoard, all => all.BaseBoard),
            Batteries = Latest(SnapshotTypes.Batteries, all => all.Batteries),
            ComputerSystem = Latest(SnapshotTypes.ComputerSystem, all => all.ComputerSystem),
            ComputerSystemProduct = Latest(SnapshotTypes.ComputerSystemProduct, all => all.ComputerSystemProduct),
            DesktopMonitors = Latest(SnapshotTypes.DesktopMonitors, all => all.DesktopMonitors),
            DiskDrives = Latest(SnapshotTypes.DiskDrives, all => all.DiskDrives),
            DiskPartitions = Latest(SnapshotTypes.DiskPartitions, all => all.DiskPartitions),
            EnvironmentVariables = Latest(SnapshotTypes.EnvironmentVariables, all => all.EnvironmentVariables),
            Fans = Latest(SnapshotTypes.Fans, all => all.Fans),
            LogicalDisks = Latest(SnapshotTypes.LogicalDisks, all => all.LogicalDisks),
            NetworkAdapters = Latest(SnapshotTypes.NetworkAdapters, all => all.NetworkAdapters),
            NetworkAdapterConfigurations = Latest(SnapshotTypes.NetworkAdapterConfigurations, all => all.NetworkAdapterConfigurations),
            OperatingSystem = Latest(SnapshotTypes.OperatingSystem, all => all.OperatingSystem),
            PhysicalMemory = Latest(SnapshotTypes.PhysicalMemory, all => all.PhysicalMemory),
            Printers = Latest(SnapshotTypes.Printers, all => all.Printers),
            Processors = Latest(SnapshotTypes.Processors, all => all.Processors),
            Processes = Latest(SnapshotTypes.Processes, all => all.Processes),
            Services = Latest(SnapshotTypes.Services, all => all.Services),
            SoundDevices = Latest(SnapshotTypes.SoundDevices, all => all.SoundDevices),
            StartupCommands = Latest(SnapshotTypes.StartupCommands, all => all.StartupCommands),
            ThermalZones = Latest(SnapshotTypes.ThermalZones, all => all.ThermalZones),
            TimeZone = Latest(SnapshotTypes.TimeZone, all => all.TimeZone),
            UserAccounts = Latest(SnapshotTypes.UserAccounts, all => all.UserAccounts),
            VideoControllers = Latest(SnapshotTypes.VideoControllers, all => all.VideoControllers),
            Volumes = Latest(SnapshotTypes.Volumes, all => all.Volumes),
        };

        SnapshotResult<T>? Latest<T>(SnapshotTypes type, Func<MachineSnapshot, SnapshotResult<T>?> select) =>
            types.HasFlag(type) ? select(next) ?? select(last) : null;
    }
}
