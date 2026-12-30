using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>A folder that the user can choose and open.</summary>
/// <param name="title">What is in the folder.</param>
/// <param name="path">The path that Miru starts with.</param>
/// <param name="key">The name in the settings file. The compiler fills in the name of the property that holds the setting.</param>
public sealed partial class FolderSetting(string title, string path, [CallerMemberName] string key = "") : Setting(title, string.Empty, key)
{
    /// <summary>The path that Miru starts with.</summary>
    private readonly string _default = path;

    /// <summary>The path.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Name))]
    public partial string Path { get; set; } = path;

    /// <summary>The path without the name of the user, such as "~/.local/share/Miru", or "%LOCALAPPDATA%\Miru" on Windows.</summary>
    public string Name
    {
        get
        {
            var (folder, name) = OperatingSystem.IsWindows()
                ? (Environment.SpecialFolder.LocalApplicationData, "%LOCALAPPDATA%")
                : (Environment.SpecialFolder.UserProfile, "~");
            return Environment.GetFolderPath(folder) is { Length: > 0 } start && Path.StartsWith(start, StringComparison.Ordinal) ? name + Path[start.Length..] : Path;
        }
    }

    /// <inheritdoc />
    public override IEnumerable<string> Keywords => base.Keywords.Append(Name);

    /// <inheritdoc />
    public override void Reset() => Path = _default;

    /// <inheritdoc />
    public override JsonNode? Save() => Path == _default ? null : JsonValue.Create(Path);

    /// <inheritdoc />
    public override void Load(JsonNode saved) =>
        Path = saved is JsonValue value && value.TryGetValue(out string? path) && System.IO.Path.IsPathFullyQualified(path) ? path : Path;
}
