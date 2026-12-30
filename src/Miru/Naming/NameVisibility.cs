using Vaporsoft.Miru.Models;

namespace Vaporsoft.Miru.Naming;

/// <summary>Chooses the labels still needed beside a visible device name.</summary>
internal static class NameVisibility
{
    /// <summary>Checks whether a graphics heading spells out the complete maker and processor.</summary>
    /// <param name="title">The visible name.</param>
    /// <param name="maker">The adapter vendor.</param>
    /// <param name="processor">The complete processor model.</param>
    /// <returns>Whether both values already appear together.</returns>
    public static bool IncludesGraphicsDetails(string? title, string? maker, string? processor) =>
        !string.IsNullOrWhiteSpace(maker) && !string.IsNullOrWhiteSpace(processor) && Same(title, $"{maker} {processor}");

    /// <summary>Projects the rows of a visible section in Labels mode.</summary>
    /// <param name="type">The kind of hardware.</param>
    /// <param name="item">The selected part.</param>
    /// <param name="rows">The values in this section.</param>
    /// <param name="hasChoice">Whether the tab is visible.</param>
    /// <returns>The rows with distinct information.</returns>
    public static IEnumerable<HardwareValue> Labels(SnapshotTypes type, HardwareItem item, IEnumerable<HardwareValue> rows, bool hasChoice)
    {
        var title = hasChoice || item.SourceName != null ? item.Name : null;
        foreach (var row in rows)
        {
            if (row.IsPrivate || row.Note != null)
            {
                yield return row;
                continue;
            }

            if (type is SnapshotTypes.ComputerSystem or SnapshotTypes.ComputerSystemProduct && DeviceNames.IsPlaceholder(row.Property, row.Value))
            {
                continue;
            }

            switch (type, row.Property)
            {
                case (SnapshotTypes.Processors, nameof(ProcessorSnapshot.Manufacturer)):
                    yield return row with { Value = row.Value switch { "AuthenticAMD" => "AMD", "GenuineIntel" => "Intel", _ => row.Value } };
                    break;
                case (SnapshotTypes.DesktopMonitors, nameof(DesktopMonitorSnapshot.MonitorType)) when Same(title, row.Value):
                case (SnapshotTypes.NetworkAdapters, nameof(NetworkAdapterSnapshot.ProductName)) when Same(title, row.Value):
                case (SnapshotTypes.SoundDevices, nameof(SoundDeviceSnapshot.ProductName)) when Same(title, row.Value):
                case (SnapshotTypes.SoundDevices, nameof(SoundDeviceSnapshot.Description)) when Same(title, row.Value) || Same(Shared(nameof(SoundDeviceSnapshot.ProductName)), row.Value):
                case (SnapshotTypes.VideoControllers, nameof(VideoControllerSnapshot.VideoProcessor)) when Same(title, row.Value):
                case (SnapshotTypes.VideoControllers, nameof(VideoControllerSnapshot.VideoProcessor) or nameof(VideoControllerSnapshot.AdapterCompatibility))
                    when IncludesGraphicsDetails(title, Shared(nameof(VideoControllerSnapshot.AdapterCompatibility)), Shared(nameof(VideoControllerSnapshot.VideoProcessor))):
                    break;
                default:
                    yield return row;
                    break;
            }
        }

        string? Shared(string property) => item.Shared.FirstOrDefault(value => !value.IsPrivate && value.Property == property)?.Value;
    }

    /// <summary>Compares full public names, ignoring spacing and letter case.</summary>
    /// <param name="first">The visible name.</param>
    /// <param name="second">The candidate duplicate.</param>
    /// <returns>Whether both name the same thing.</returns>
    private static bool Same(string? first, string second) =>
        first != null && string.Equals(Compact(first), Compact(second), StringComparison.OrdinalIgnoreCase);

    /// <summary>Collapses runs of whitespace.</summary>
    /// <param name="text">The reported name.</param>
    /// <returns>The spaced name.</returns>
    private static string Compact(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
