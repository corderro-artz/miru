using System.Collections.Frozen;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Models;

/// <summary>Writes a snapshot for a file, without the values that the user hides.</summary>
public static class SnapshotJson
{
    /// <summary>
    /// The values that identify the computer or a part of it, by their names in the file. Miru does not show all of them.
    /// The device IDs are here because those of batteries, USB devices and volumes contain a serial number.
    /// </summary>
    public static FrozenSet<string> Identifiers { get; } = FrozenSet.Create(
        "assetTag",
        "deviceId",
        "guid",
        "identifyingNumber",
        "macAddress",
        "networkAddresses",
        "otherIdentifyingInfo",
        "permanentAddress",
        "plusProductId",
        "pnpDeviceId",
        "serialNumber",
        "settingId",
        "sid",
        "uniqueId",
        "userSid",
        "uuid",
        "volumeSerialNumber");

    /// <summary>Writes the snapshot.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="settings">The settings, with what is hidden.</param>
    /// <returns>The snapshot as JSON, which the Akira library can read.</returns>
    public static string Write(MachineSnapshot snapshot, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var root = Clean(string.Empty, JsonSerializer.SerializeToNode(snapshot, AkiraJsonContext.Default.MachineSnapshot))!;
        // A caller can assemble a snapshot from typed DTOs without a collector-version stamp.
        // These fields are still being serialized with this exact app/library schema.
        if (root["akiraVersion"] == null)
        {
            root["akiraVersion"] = typeof(MachineSnapshot).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        }

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new() { Indented = true }))
        {
            root.WriteTo(writer);
        }

        return Encoding.UTF8.GetString(stream.ToArray());

        // An item of a list has the name of the list.
        JsonNode? Clean(string name, JsonNode? node) => node switch
        {
            null => null,
            JsonObject values => new JsonObject(values.Select(value => KeyValuePair.Create(value.Key, Clean(value.Key, value.Value)))),
            JsonArray items => new JsonArray([.. items.Select(item => Clean(name, item))]),
            _ when IsHidden(name) => node.GetValueKind() == JsonValueKind.Number ? null : PrivateText.Hidden,
            JsonValue value when settings.HideIdentifiers.IsOn && value.TryGetValue(out string? text) => PrivateText.Mask(text),
            _ => node.DeepClone(),
        };

        bool IsHidden(string name) =>
            (settings.HideIdentifiers.IsOn && Identifiers.Contains(name))
            || (settings.HideCommandLines.IsOn && name == "commandLine")
            || (settings.HideVariables.IsOn && name == "variableValue");
    }
}
