using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Vaporsoft.Miru.Models;

namespace Vaporsoft.Miru.Reading;

/// <summary>The folder with the saved snapshots. The name of each file tells when it was saved, in UTC.</summary>
/// <param name="path">Gives the path of the folder, which the user can change.</param>
/// <param name="legacyPath">The old desktop folder to browse alongside the default Miru folder.</param>
public sealed class SnapshotFolder(Func<string> path, string? legacyPath = null)
{
    /// <summary>The UTC timestamp shared by both desktop applications.</summary>
    private const string Stamp = "yyyy-MM-dd'T'HH-mm-ss'Z'";

    /// <summary>The prefix used for new saves.</summary>
    private const string Prefix = "miru-";

    /// <summary>The prefix of snapshots from the earlier desktop app.</summary>
    private const string LegacyPrefix = "akira-";

    /// <summary>
    /// The path for the user who is signed in. It is not in Documents, because programs such as OneDrive copy that folder
    /// to other computers.
    /// </summary>
    public static string StandardPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Miru", "Snapshots");

    /// <summary>The previous desktop app's default folder.</summary>
    internal static string LegacyPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Akira", "Snapshots");

    /// <summary>When Miru last saved a snapshot. Older files from another app do not delay a scheduled save.</summary>
    public DateTimeOffset? Last => Files().Where(file => !file.IsLegacy).Max(file => (DateTimeOffset?)file.At);

    /// <summary>Saves a snapshot.</summary>
    /// <param name="text">The snapshot as JSON.</param>
    /// <param name="at">The moment.</param>
    public void Save(string text, DateTimeOffset at)
    {
        // The file gets its name when it is complete, so that Miru never leaves half a snapshot behind.
        var folder = path();
        Directory.CreateDirectory(folder);
        var next = Path.Combine(folder, $"snapshot-{Guid.NewGuid():N}.new");
        var stamp = Prefix + at.UtcDateTime.ToString(Stamp, CultureInfo.InvariantCulture);
        try
        {
            File.WriteAllText(next, text);
            for (var sequence = 1; ; sequence++)
            {
                var suffix = sequence == 1 ? string.Empty : $"-{sequence.ToString(CultureInfo.InvariantCulture)}";
                var destination = Path.Combine(folder, $"{stamp}{suffix}.json");
                try
                {
                    File.Move(next, destination);
                    return;
                }
                catch (IOException) when (File.Exists(destination))
                {
                    // A snapshot already has this name. Keep it and try the next number.
                }
            }
        }
        finally
        {
            File.Delete(next);
        }
    }

    /// <summary>Deletes old snapshots, and nothing else.</summary>
    /// <param name="moment">The moment. Older snapshots are deleted.</param>
    public void DeleteBefore(DateTimeOffset moment)
    {
        foreach (var file in Files().Where(file => !file.IsLegacy && file.At < moment).ToList())
        {
            File.Delete(file.Path);
        }
    }

    /// <summary>Reads a snapshot.</summary>
    /// <param name="saved">The snapshot.</param>
    /// <returns>What is in it.</returns>
    public static MachineSnapshot Read(SavedSnapshot saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        using var file = File.OpenRead(saved.Path);
        var root = JsonNode.Parse(file, documentOptions: new() { AllowDuplicateProperties = false }) ?? throw new JsonException("The file is empty.");
        if (root is JsonObject snapshot)
        {
            // Earlier betas used different keys and units. Never silently reinterpret their data.
            var producer = (snapshot["akiraVersion"] as JsonValue)?.TryGetValue<string>(out var version) == true
                ? version.Split('+', 2)[0] : null;
            if (producer is not ("1.0.0-beta.2" or "1.0.0-beta.3" or "1.0.0-beta.4"))
            {
                throw new JsonException("This snapshot uses an unknown or incompatible library format. Open it with the Miru version that saved it, or take a new reading.");
            }

            // Version 0.4.0-alpha wrote "Hidden" even for these nullable numbers.
            RestoreHiddenNumbers(snapshot["volumes"], "serialNumber");
            RestoreHiddenNumbers(snapshot["diskPartitions"], "otherIdentifyingInfo");
        }

        return root.Deserialize(AkiraJsonContext.Default.MachineSnapshot) ?? throw new JsonException("The file is empty.");

        static void RestoreHiddenNumbers(JsonNode? result, string name)
        {
            if (result is JsonObject values && values["data"] is JsonArray items)
            {
                foreach (var item in items.OfType<JsonObject>())
                {
                    if (item[name] is JsonValue value && value.TryGetValue(out string? text) && text == PrivateText.Hidden)
                    {
                        item[name] = null;
                    }
                }
            }
        }
    }

    /// <summary>Finds the snapshots.</summary>
    /// <param name="reportUnavailable">Report an inaccessible library to the browser instead of treating it as absent.</param>
    /// <returns>The snapshots, in any order.</returns>
    public IEnumerable<SavedSnapshot> Files(bool reportUnavailable = false)
    {
        var folder = path();
        foreach (var snapshot in Scan(folder, reportUnavailable))
        {
            yield return snapshot;
        }

        if (legacyPath is not null && folder == StandardPath && legacyPath != folder)
        {
            foreach (var snapshot in Scan(legacyPath, reportUnavailable).Where(file => file.IsLegacy))
            {
                yield return snapshot;
            }
        }
    }

    /// <summary>Reads only recognized filenames from one directory.</summary>
    /// <param name="folder">The directory to scan.</param>
    /// <param name="reportUnavailable">Whether to report access errors.</param>
    /// <returns>The recognized snapshots.</returns>
    private static IEnumerable<SavedSnapshot> Scan(string folder, bool reportUnavailable)
    {
        if (!reportUnavailable && !Directory.Exists(folder))
        {
            yield break;
        }

        string[] files;
        try
        {
            files = Directory.GetFiles(folder, "*.json");
        }
        catch (DirectoryNotFoundException) when (!File.Exists(folder))
        {
            // First run: the snapshot folder is created on the first save.
            yield break;
        }

        foreach (var file in files)
        {
            if (!file.EndsWith(".json", StringComparison.Ordinal))
            {
                continue;
            }

            var name = Path.GetFileNameWithoutExtension(file);
            var legacy = name.StartsWith(LegacyPrefix, StringComparison.Ordinal);
            if (!legacy && !name.StartsWith(Prefix, StringComparison.Ordinal))
            {
                continue;
            }

            var stem = name[(legacy ? LegacyPrefix.Length : Prefix.Length)..];
            var separator = stem.IndexOf("Z-", StringComparison.Ordinal);
            var sequence = 1;
            if (separator >= 0)
            {
                var suffix = stem[(separator + 2)..];
                if (!int.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out sequence)
                    || sequence < 2 || suffix != sequence.ToString(CultureInfo.InvariantCulture))
                {
                    continue;
                }

                stem = stem[..(separator + 1)];
            }

            if (DateTimeOffset.TryParseExact(stem, Stamp, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at))
            {
                yield return new(file, at) { Sequence = sequence, IsLegacy = legacy };
            }
        }
    }
}
