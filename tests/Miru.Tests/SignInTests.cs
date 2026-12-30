using System.Runtime.Versioning;
using System.Xml.Linq;
using Microsoft.Win32;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks that Miru starts when the user signs in, and stops doing so.</summary>
public sealed class SignInTests : IDisposable
{
    /// <summary>A program whose path has every character that needs care.</summary>
    private static readonly string[] Command = ["/opt/My \"100%\" $apps & more/Miru", "--tray"];

    /// <summary>A folder for this test only.</summary>
    private readonly string _folder = Directory.CreateTempSubdirectory("miru-").FullName;

    /// <summary>A place in the registry for this test only.</summary>
    private readonly string _key = $@"Software\Vaporsoft\Miru.Tests\{Guid.NewGuid():N}";

    /// <inheritdoc />
    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
        if (OperatingSystem.IsWindows())
        {
            Registry.CurrentUser.DeleteSubKeyTree(_key, throwOnMissingSubKey: false);
        }
    }

    /// <summary>The entry follows the setting. Turning off what is not there does nothing.</summary>
    [Fact]
    public void EntryFollowsTheSetting()
    {
        var place = OperatingSystem.IsWindows() ? _key : Path.Combine(_folder, "autostart", "miru");
        var entry = new SignInEntry(place);
        Assert.Null(entry.Set(false));
        Assert.Null(Read(place));

        Assert.Null(entry.Set(true));
        Assert.Contains("--tray", Read(place), StringComparison.Ordinal);
        Assert.Contains(Path.GetFileName(Environment.ProcessPath!), Read(place), StringComparison.Ordinal);

        Assert.Null(entry.Set(false));
        Assert.Null(Read(place));
    }

    /// <summary>Miru tells when the system refuses the change.</summary>
    [Fact]
    public void FailureIsReported()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.SkipWhen(true, "The registry of the user can always be written.");
        }

        File.WriteAllText(Path.Combine(_folder, "file"), string.Empty);
        Assert.Equal("Start at sign-in could not be changed", new SignInEntry(Path.Combine(_folder, "file", "miru")).Set(true)?.Title);
    }

    /// <summary>Miru starts at sign-in only when the user asks for it, and the setting changes the entry at once.</summary>
    [Fact]
    public void OnlyWhenAsked()
    {
        var place = OperatingSystem.IsWindows() ? _key : Path.Combine(_folder, "miru");
        var main = new ViewModels.MainViewModel(options => new FakeCollector(options), signIn: new(place));
        Assert.Null(Read(place));
        main.Settings.StartAtSignIn.IsOn = true;
        Assert.NotNull(Read(place));
        main.Settings.StartAtSignIn.IsOn = false;
        Assert.Null(Read(place));
        Assert.Empty(main.Alerts);
    }

    /// <summary>Linux reads the command by the rules for desktop entries.</summary>
    [Fact]
    public void DesktopEntryIsQuoted() => Assert.Contains(
        "\nExec=\"/opt/My \\\\\"100%%\\\\\" \\\\$apps & more/Miru\" \"--tray\"\n", SignInEntry.DesktopEntry(Command), StringComparison.Ordinal);

    /// <summary>macOS reads the command from a property list.</summary>
    [Fact]
    public void LaunchAgentIsValid()
    {
        var plist = XDocument.Parse(SignInEntry.LaunchAgent(Command));
        Assert.Equal(Command, plist.Descendants("array").Single().Elements("string").Select(argument => argument.Value));
        Assert.Contains("RunAtLoad", plist.Descendants("key").Select(key => key.Value));
    }

    /// <summary>Reads the entry.</summary>
    /// <param name="place">Where it is.</param>
    /// <returns>What is in it, or null if there is none.</returns>
    private static string? Read(string place) => OperatingSystem.IsWindows() ? ReadRegistry(place) : File.Exists(place) ? File.ReadAllText(place) : null;

    /// <summary>Reads the entry from the registry.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The command, or null if there is none.</returns>
    [SupportedOSPlatform("windows")]
    private static string? ReadRegistry(string key)
    {
        using var opened = Registry.CurrentUser.OpenSubKey(key);
        return opened?.GetValue("Miru") as string;
    }
}
