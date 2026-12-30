using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>One row of the settings: a title and an explanation, with a control beside them.</summary>
/// <param name="title">What the setting does.</param>
/// <param name="help">What the user should know about it.</param>
/// <param name="key">The name in the settings file, or nothing if there is nothing to save.</param>
public abstract class Setting(string title, string help, string key) : ObservableObject
{
    /// <summary>The name in the settings file, or nothing if there is nothing to save.</summary>
    public string Key { get; } = key;

    /// <summary>What the setting does.</summary>
    public string Title { get; } = title;

    /// <summary>What the user should know about it.</summary>
    public string Help { get; } = help;

    /// <summary>Whether there is anything to know about it.</summary>
    public bool HasHelp => Help.Length > 0;

    /// <summary>The words that a search finds the setting by.</summary>
    public virtual IEnumerable<string> Keywords => [Title, Help];

    /// <summary>Goes back to the value that Miru starts with.</summary>
    public virtual void Reset()
    {
    }

    /// <summary>Writes the value for the settings file.</summary>
    /// <returns>The value, or null if the user did not change it.</returns>
    public virtual JsonNode? Save() => null;

    /// <summary>Takes the value from the settings file. A value that is not possible changes nothing.</summary>
    /// <param name="saved">The value.</param>
    public virtual void Load(JsonNode saved)
    {
    }

    /// <summary>Reads a value from the settings file.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="saved">What is in the file.</param>
    /// <param name="options">The values that are possible.</param>
    /// <param name="standard">The value to use when the file has none of them.</param>
    /// <returns>The value.</returns>
    protected static T Read<T>(JsonNode? saved, IEnumerable<T> options, T standard) =>
        saved is JsonValue value && value.TryGetValue(out T? found) && options.Contains(found) ? found : standard;

    /// <summary>Reads whether something is on from the settings file.</summary>
    /// <param name="saved">What is in the file.</param>
    /// <param name="standard">The value to use when the file has none.</param>
    /// <returns>Whether it is on.</returns>
    protected static bool Read(JsonNode? saved, bool standard) => Read(saved, [true, false], standard);
}
