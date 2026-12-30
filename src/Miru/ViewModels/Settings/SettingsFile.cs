using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Vaporsoft.Miru.Models;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>
/// The file that keeps the settings. It holds only what the user changed, so that better standard values still arrive with
/// a new version.
/// </summary>
/// <param name="path">The path of the file.</param>
/// <param name="importFrom">An optional legacy file to import only when Miru has no saved settings.</param>
public sealed class SettingsFile(string path, string? importFrom = null)
{
    /// <summary>What is in the file, or would be if it had to be written now.</summary>
    private string _text = string.Empty;

    /// <summary>Whether the last attempt to write failed, and the user knows.</summary>
    private bool _hasFailed;

    /// <summary>The path for the user who is signed in.</summary>
    public static string StandardPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Miru", "settings.json");

    /// <summary>Creates the normal settings store, optionally importing the previous desktop settings.</summary>
    /// <param name="import">Whether the user requested a one-time import.</param>
    /// <returns>The settings store.</returns>
    internal static SettingsFile Open(bool import)
    {
        var old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Akira", "settings.json");
        return new(StandardPath, import ? old : null);
    }

    /// <summary>Applies the file. Values that this version does not know are left out.</summary>
    /// <param name="settings">The settings.</param>
    /// <returns>An alert if the file could not be read, or null.</returns>
    public AlertEntry? Load(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        AlertEntry? alert = null;
        try
        {
            var source = File.Exists(path) ? path : importFrom;
            if (source is not null)
            {
                var saved = JsonNode.Parse(File.ReadAllText(source), documentOptions: new() { AllowDuplicateProperties = false }) as JsonObject
                    ?? throw new JsonException("It does not hold settings.");
                if (source != path)
                {
                    // Starting at sign-in is specific to the executable. The old registration stays intact.
                    saved.Remove(nameof(AppSettings.StartAtSignIn));
                    if (saved[nameof(AppSettings.AlertDelivery)] is JsonValue value &&
                        value.TryGetValue<string>(out var delivery) && delivery == "Only in Akira")
                    {
                        saved[nameof(AppSettings.AlertDelivery)] = "Only in Miru";
                    }
                }
                foreach (var setting in settings.All)
                {
                    if (saved[setting.Key] is { } value)
                    {
                        setting.Load(value);
                    }
                }

                if (source != path)
                {
                    Store(Write(settings), overwrite: false);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            alert = Alert("read", "Miru uses its standard settings. The next change replaces the file.", exception);
        }

        _text = Write(settings);
        return alert;
    }

    /// <summary>Writes the file, if anything in it is different.</summary>
    /// <param name="settings">The settings.</param>
    /// <returns>An alert if the file could not be written and the user does not know yet, or null.</returns>
    public AlertEntry? Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var text = Write(settings);
        if (text == _text)
        {
            return null;
        }

        try
        {
            Store(text, overwrite: true);
            (_text, _hasFailed) = (text, false);
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            var isKnown = _hasFailed;
            _hasFailed = true;
            return isKnown ? null : Alert("saved", "Miru tries again at the next change.", exception);
        }
    }

    /// <summary>Publishes the complete settings file in one move.</summary>
    /// <param name="text">The serialized settings.</param>
    /// <param name="overwrite">Whether to replace an existing Miru profile.</param>
    private void Store(string text, bool overwrite)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var next = path + "." + Guid.NewGuid().ToString("N") + ".new";
        try
        {
            File.WriteAllText(next, text);
            File.Move(next, path, overwrite);
        }
        finally
        {
            File.Delete(next);
        }
    }

    /// <summary>Writes the settings that are not at their standard value.</summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The settings as JSON.</returns>
    private static string Write(AppSettings settings)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new() { Indented = true }))
        {
            new JsonObject(settings.All.Select(setting => KeyValuePair.Create(setting.Key, setting.Save())).Where(value => value.Value is not null)).WriteTo(writer);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>Tells that something went wrong with the file.</summary>
    /// <param name="action">What could not be done.</param>
    /// <param name="help">What happens now.</param>
    /// <param name="exception">The reason.</param>
    /// <returns>The alert.</returns>
    private static AlertEntry Alert(string action, string help, Exception exception) =>
        new(StatusKind.Danger, $"The settings could not be {action}", $"{help} {exception.Message}", DateTime.Now);
}
