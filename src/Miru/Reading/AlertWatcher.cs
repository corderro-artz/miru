using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Reading;

/// <summary>Notices when a value goes over its limit, and when hardware or a network comes or goes.</summary>
/// <param name="settings">The settings, with the limits.</param>
public sealed class AlertWatcher(AppSettings settings)
{
    /// <summary>The hardware that people add and remove. Displays are not in it, because they also leave when they sleep.</summary>
    private const SnapshotTypes Watched = SnapshotTypes.DiskDrives | SnapshotTypes.VideoControllers | SnapshotTypes.SoundDevices | SnapshotTypes.Printers;

    /// <summary>How long a load must stay above its limit.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);

    /// <summary>The longest time between two readings of the load that still belong together. On battery, a minute can pass.</summary>
    private static readonly TimeSpan LongestGap = TimeSpan.FromSeconds(90);

    /// <summary>The volumes that are over the limit, and were already reported.</summary>
    private readonly HashSet<string> _full = [];

    /// <summary>Since when a load is above its limit, and whether it was already reported.</summary>
    private readonly Dictionary<LimitSetting, (DateTimeOffset Since, bool IsReported)> _high = [];

    /// <summary>When the load was last read.</summary>
    private DateTimeOffset _lastLoad;

    /// <summary>Compares a new snapshot with what was there before.</summary>
    /// <param name="last">What was there before.</param>
    /// <param name="next">What was read now.</param>
    /// <returns>What Miru noticed.</returns>
    public IReadOnlyList<AlertEntry> Look(MachineSnapshot last, MachineSnapshot next)
    {
        ArgumentNullException.ThrowIfNull(next);
        var at = next.CollectedAtUtc.LocalDateTime;
        return [.. Volumes(next), .. Loads(next), .. Hardware(last, next), .. Networks(last, next)];

        AlertEntry Alert(StatusKind kind, string title, string detail) => new(kind, title, detail, at);

        IEnumerable<AlertEntry> Volumes(MachineSnapshot snapshot)
        {
            foreach (var volume in VolumeUse.Read(snapshot))
            {
                if (!settings.VolumeLimit.IsOver(volume.Used))
                {
                    _full.Remove(volume.Name);
                }
                else if (_full.Add(volume.Name))
                {
                    yield return Alert(StatusKind.Warn, $"{volume.Name} is {volume.Used}% full", $"{volume.Free} of {volume.Size} is free.");
                }
            }
        }

        IEnumerable<AlertEntry> Loads(MachineSnapshot snapshot)
        {
            if (LoadSample.Read(snapshot) is not { } load)
            {
                yield break;
            }

            if (load.At - _lastLoad > LongestGap)
            {
                _high.Clear();
            }

            _lastLoad = load.At;
            foreach (var (limit, value, name) in new[] { (settings.ProcessorLimit, load.Processor, "The processor load"), (settings.MemoryLimit, load.Memory, "The memory in use") })
            {
                if (!limit.IsOver(value))
                {
                    _high.Remove(limit);
                }
                else if (!_high.TryGetValue(limit, out var high))
                {
                    _high[limit] = (load.At, false);
                }
                else if (!high.IsReported && load.At - high.Since > Patience)
                {
                    _high[limit] = (high.Since, true);
                    yield return Alert(StatusKind.Warn, $"{name} is above {limit.Limit}%", "For longer than one minute.");
                }
            }
        }

        IEnumerable<AlertEntry> Hardware(MachineSnapshot before, MachineSnapshot after) =>
            from type in HardwareCatalog.Types
            where settings.HardwareChanges.IsOn && Watched.HasFlag(type.Type)
            let old = type.Read(before)
            let now = type.Read(after)
            where old is { State: ReadState.Complete or ReadState.Empty } && now is { State: ReadState.Complete or ReadState.Empty }
            from change in Changes(now, old, "added").Concat(Changes(old, now, "removed"))
            select change;

        IEnumerable<AlertEntry> Changes(HardwareKind kind, HardwareKind other, string verb) =>
            kind.Items.ExceptBy(other.Items.Select(item => (item.SelectionKey, item.ReportedName)), item => (item.SelectionKey, item.ReportedName))
                .Select(item => Alert(StatusKind.Info, $"{item.Name} was {verb}", kind.Name));

        IEnumerable<AlertEntry> Networks(MachineSnapshot before, MachineSnapshot after) =>
            from adapter in after.NetworkAdapters?.Data ?? []
            where before.NetworkAdapters is { Success: true, IsPartial: false } && after.NetworkAdapters is { Success: true, IsPartial: false }
                && settings.NetworkChanges.IsOn && adapter is { NetConnectionId: not null, PhysicalAdapter: true }
            let old = before?.NetworkAdapters?.Data?.FirstOrDefault(other => other.NetConnectionId == adapter.NetConnectionId)
            where old is not null && IsConnected(old) != IsConnected(adapter)
            select Alert(StatusKind.Info, $"{adapter.NetConnectionId} {(IsConnected(adapter) ? "connected" : "disconnected")}", adapter.Name ?? string.Empty);
    }

    /// <summary>Checks whether a network is connected.</summary>
    /// <param name="adapter">The adapter.</param>
    /// <returns>Whether it is connected.</returns>
    private static bool IsConnected(NetworkAdapterSnapshot adapter) => adapter.NetConnectionStatus == NetConnectionStatus.Connected;
}
