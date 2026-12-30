namespace Vaporsoft.Miru.Models;

/// <summary>How busy the computer was at one moment.</summary>
/// <param name="At">The moment.</param>
/// <param name="Processor">The processor load in percent, or null if the system does not tell.</param>
/// <param name="Memory">The memory in use in percent, or null if it was not read.</param>
public sealed record LoadSample(DateTimeOffset At, double? Processor, double? Memory)
{
    /// <summary>The types that hold the load.</summary>
    public const SnapshotTypes Types = SnapshotTypes.Processors | SnapshotTypes.OperatingSystem;

    /// <summary>Reads the load.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The load, or null if the snapshot does not contain it.</returns>
    public static LoadSample? Read(MachineSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var system = snapshot.OperatingSystem?.Data;
        return snapshot.Processors is null && snapshot.OperatingSystem is null ? null : new(
            snapshot.CollectedAtUtc,
            snapshot.Processors?.Data?.Average(processor => (double?)processor.LoadPercentage),
            system is { TotalVisibleMemorySize: > 0 and var total, FreePhysicalMemory: { } free } ? 100 - (100.0 * free / total) : null);
    }
}
