using CommunityToolkit.Mvvm.ComponentModel;
using Vaporsoft.Miru.Models;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>The load of the last minute, and when Miru last read anything.</summary>
public sealed partial class LiveReadings : ObservableObject
{
    /// <summary>How long a load is kept.</summary>
    private static readonly TimeSpan Kept = TimeSpan.FromMinutes(1);

    /// <summary>The longest time between two readings that the chart still connects.</summary>
    private TimeSpan _longestGap = TimeSpan.FromSeconds(12);

    /// <summary>The load of the last minute, oldest first.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLoad))]
    [NotifyPropertyChangedFor(nameof(Processor))]
    [NotifyPropertyChangedFor(nameof(Memory))]
    [NotifyPropertyChangedFor(nameof(ProcessorLine))]
    [NotifyPropertyChangedFor(nameof(MemoryLine))]
    public partial IReadOnlyList<LoadSample> Samples { get; private set; } = [];

    /// <summary>When Miru last read anything.</summary>
    [ObservableProperty]
    public partial DateTime? ReadAt { get; private set; }

    /// <summary>Whether reading is paused.</summary>
    [ObservableProperty]
    public partial bool IsPaused { get; set; }

    /// <summary>Whether either load reading actually has a value.</summary>
    public bool HasLoad => Processor.HasValue || Memory.HasValue;

    /// <summary>The processor load now, in percent.</summary>
    public double? Processor => Samples is [.., var last] ? last.Processor : null;

    /// <summary>The memory in use now, in percent.</summary>
    public double? Memory => Samples is [.., var last] ? last.Memory : null;

    /// <summary>The processor load of the last minute for the chart, one value for each second.</summary>
    public IReadOnlyList<double> ProcessorLine => Line(sample => sample.Processor);

    /// <summary>The memory in use in the last minute for the chart, one value for each second.</summary>
    public IReadOnlyList<double> MemoryLine => Line(sample => sample.Memory);

    /// <summary>Shows a new reading.</summary>
    /// <param name="next">What was read now.</param>
    /// <param name="types">The types that are read at all.</param>
    /// <param name="cadence">The active polling interval. Do not treat a slower battery schedule as a pause.</param>
    public void Show(MachineSnapshot next, SnapshotTypes types, TimeSpan cadence = default)
    {
        ArgumentNullException.ThrowIfNull(next);
        if (next.CollectedAtUtc != default)
        {
            ReadAt = next.CollectedAtUtc.LocalDateTime;
        }

        if ((types & LoadSample.Types) == SnapshotTypes.None)
        {
            Samples = [];
            return;
        }

        _longestGap = TimeSpan.FromSeconds(Math.Max(12, cadence.TotalSeconds + 5));
        var samples = Samples;
        if (LoadSample.Read(next) is { } load)
        {
            samples = [.. samples.Where(sample => load.At - sample.At <= Kept), load];
        }

        if (!types.HasFlag(SnapshotTypes.Processors) && samples.Any(sample => sample.Processor.HasValue))
        {
            samples = [.. samples.Select(sample => sample with { Processor = null })];
        }

        if (!types.HasFlag(SnapshotTypes.OperatingSystem) && samples.Any(sample => sample.Memory.HasValue))
        {
            samples = [.. samples.Select(sample => sample with { Memory = null })];
        }

        Samples = samples;
    }

    /// <summary>Finds a value for each second. The chart gives every value the same room, but readings can be further apart.</summary>
    /// <param name="read">Reads the value of a sample.</param>
    /// <returns>The values, oldest first. Seconds without a reading nearby have none.</returns>
    private double[] Line(Func<LoadSample, double?> read)
    {
        return Samples is [.., var last] ? [.. Enumerable.Range(0, (int)Kept.TotalSeconds + 1).Select(second => At(last.At - Kept + TimeSpan.FromSeconds(second)))] : [];

        double At(DateTimeOffset moment)
        {
            if (Samples.LastOrDefault(sample => sample.At <= moment) is not { } before || Samples.First(sample => sample.At >= moment) is not { } after || after.At - before.At > _longestGap)
            {
                return double.NaN;
            }

            var share = after.At == before.At ? 0 : (moment - before.At) / (after.At - before.At);
            return read(before) + (share * (read(after) - read(before))) ?? double.NaN;
        }
    }
}
