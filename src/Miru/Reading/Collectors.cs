namespace Vaporsoft.Miru.Reading;

/// <summary>Chooses the package of the Akira library for this system.</summary>
public static class Collectors
{
    /// <summary>Creates the collector of this system.</summary>
    /// <param name="options">What to read.</param>
    /// <returns>The collector.</returns>
    public static IMachineSnapshotCollector Create(MachineSnapshotOptions options) =>
        OperatingSystem.IsWindows() ? new Vaporsoft.Akira.Windows.MachineSnapshotCollector(options)
        : OperatingSystem.IsMacOS() ? new Vaporsoft.Akira.MacOS.MachineSnapshotCollector(options)
        : new Vaporsoft.Akira.Linux.MachineSnapshotCollector(options);

    /// <summary>
    /// Reads as administrator, if this process was started for that. The library starts Miru a second time for it, without
    /// a window, after the user agreed.
    /// </summary>
    /// <returns>Whether that was so. The process is then done.</returns>
    public static bool TryRunHelper() => Create(new()).TryRunHelperAsync().GetAwaiter().GetResult();
}
