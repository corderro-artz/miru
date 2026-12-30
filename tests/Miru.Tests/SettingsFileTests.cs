using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks that the settings are still there after a restart.</summary>
public sealed class SettingsFileTests : IDisposable
{
    /// <summary>A folder for this test only.</summary>
    private readonly string _folder = Directory.CreateTempSubdirectory("miru-").FullName;

    /// <summary>The file. Its folder does not exist yet.</summary>
    private string File => Path.Combine(_folder, "Miru", "settings.json");

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>The explicit import preserves the old file and never overwrites an existing Miru profile.</summary>
    [Fact]
    public void ImportsLegacySettingsOnce()
    {
        var legacy = Path.Combine(_folder, "Akira", "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(legacy)!);
        var data = new System.Text.Json.Nodes.JsonObject
        {
            ["AlertDelivery"] = "Only in Akira",
            ["StartAtSignIn"] = true,
            ["Theme"] = "Dark",
            ["SnapshotPath"] = _folder,
            ["HideIdentifiers"] = false,
        }.ToJsonString();
        System.IO.File.WriteAllText(legacy, data);
        var settings = new AppSettings();
        Assert.Null(new SettingsFile(File, legacy).Load(settings));
        Assert.Equal("Only in Miru", settings.AlertDelivery.Selected);
        Assert.Equal(_folder, settings.SnapshotPath.Path);
        Assert.False(settings.StartAtSignIn.IsOn);
        Assert.False(settings.HideIdentifiers.IsOn);
        Assert.Equal(data, System.IO.File.ReadAllText(legacy));

        Start().Settings.Theme.Selected = "Light";
        var reopened = new AppSettings();
        Assert.Null(new SettingsFile(File, legacy).Load(reopened));
        Assert.Equal("Light", reopened.Theme.Selected);
        Assert.Equal("Only in Miru", reopened.AlertDelivery.Selected);
        Assert.Equal(data, System.IO.File.ReadAllText(legacy));
    }

    /// <summary>Every setting is still there after a restart. A setting that someone adds later is checked too.</summary>
    [Fact]
    public void EverySettingIsKept()
    {
        var before = Start().Settings;
        foreach (var setting in before.All)
        {
            Change(setting);
        }

        var after = Start().Settings;
        var standard = new AppSettings();
        Assert.Equal(before.All.Select(Describe), after.All.Select(Describe));
        Assert.All(after.All.Zip(standard.All), pair => Assert.NotEqual(Describe(pair.Second), Describe(pair.First)));
    }

    /// <summary>Every setting on a page is saved under its own name, except the rows that only inform.</summary>
    [Fact]
    public void KeysAreUnique()
    {
        var settings = new AppSettings();
        var keys = settings.All.Select(setting => setting.Key).ToList();
        Assert.Equal(keys.Distinct(), keys);
        Assert.Contains(nameof(AppSettings.HideCommandLines), keys);
        Assert.Contains(nameof(AppSettings.Theme), keys);
        Assert.Contains("Hardware", keys);
        Assert.Equal(settings.Pages.SelectMany(page => page.Sections).SelectMany(section => section.Settings).Count(setting => setting is not FactSetting), keys.Count);
    }

    /// <summary>The file holds only what the user changed, so that better standard values still arrive with a new version.</summary>
    [Fact]
    public void OnlyChangesAreSaved()
    {
        var settings = Start().Settings;
        Assert.False(System.IO.File.Exists(File));

        settings.Theme.Selected = "Dark";
        settings.VolumeLimit.Limit = 95;
        settings.Readings[1].Types[1].IsOn = false;
        Assert.Equal(
            """
            {
              "Sensors": {
                "Types": {
                  "Fans": false
                }
              },
              "VolumeLimit": {
                "Limit": 95,
                "IsOn": true
              },
              "Theme": "Dark"
            }
            """,
            System.IO.File.ReadAllText(File),
            ignoreLineEndingDifferences: true);

        settings.Theme.Reset();
        settings.VolumeLimit.Reset();
        settings.Readings[1].Reset();
        Assert.Equal("{}", System.IO.File.ReadAllText(File));
    }

    /// <summary>Opening a category in the settings is not a change, and does not write the file.</summary>
    [Fact]
    public void LookingIsNotAChange()
    {
        Start().Settings.Readings[0].IsOpen = true;
        Assert.False(System.IO.File.Exists(File));
    }

    /// <summary>Miru opens on the page that the user chose.</summary>
    [Fact]
    public void StartPageIsUsed()
    {
        Start().Settings.StartPage.Selected = "Processes";
        var main = Start();
        Assert.Same(main.Processes, main.Page);
    }

    /// <summary>Values that this version does not know are left out, and the rest is used.</summary>
    [Fact]
    public void UnknownValuesAreLeftOut()
    {
        Write("""
            {
              "Theme": "Purple", "StartPage": 3, "RunInTray": "no", "Older": true, "HideVariables": null,
              "ProcessorLimit": { "Limit": 12, "IsOn": false }, "MemoryLimit": 80,
              "Hardware": { "Interval": "Never", "Types": { "Bios": false, "Fans": false, "Processors": 1 } }, "Network": [],
              "HideCommandLines": false
            }
            """);
        var main = Start();
        var settings = main.Settings;
        Assert.Equal(("System", "Overview", true, true, false), (settings.Theme.Selected, settings.StartPage.Selected, settings.RunInTray.IsOn, settings.HideVariables.IsOn, settings.HideCommandLines.IsOn));
        Assert.Equal((90, false, 90, false), (settings.ProcessorLimit.Limit, settings.ProcessorLimit.IsOn, settings.MemoryLimit.Limit, settings.MemoryLimit.IsOn));
        Assert.Equal(("Every hour", "6 of 7", true), (settings.Readings[0].Interval, settings.Readings[0].Count, settings.Readings[3].IsOn));
        Assert.Empty(main.Alerts);
    }

    /// <summary>A damaged file gives the standard settings and an alert, and stays until the user changes something.</summary>
    /// <param name="text">What is in the file.</param>
    [Theory]
    [InlineData("")]
    [InlineData("{ \"Theme\": ")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{ \"Theme\": \"Dark\", \"Theme\": \"Light\" }")]
    public void DamagedFileIsReported(string text)
    {
        Write(text);
        var main = Start();
        Assert.Equal("System", main.Settings.Theme.Selected);
        Assert.Equal("The settings could not be read", Assert.Single(main.Alerts).Title);
        Assert.Equal(text, System.IO.File.ReadAllText(File));

        main.Settings.Theme.Selected = "Dark";
        Assert.Equal("Dark", Start().Settings.Theme.Selected);
    }

    /// <summary>When the file cannot be written, Miru says so once and goes on. It tries again at the next change.</summary>
    [Fact]
    public void FailedSaveIsReportedOnce()
    {
        var main = Start();
        Directory.CreateDirectory(File);
        main.Settings.Theme.Selected = "Dark";
        main.Settings.HideVariables.IsOn = false;
        Assert.Equal("The settings could not be saved", Assert.Single(main.Alerts).Title);

        Directory.Delete(File);
        main.Settings.RunInTray.IsOn = false;
        var settings = Start().Settings;
        Assert.Equal(("Dark", false, false), (settings.Theme.Selected, settings.HideVariables.IsOn, settings.RunInTray.IsOn));
        Assert.Equal([File], Directory.GetFiles(_folder, "*", SearchOption.AllDirectories));
    }

    /// <summary>Gives a setting another value.</summary>
    /// <param name="setting">The setting.</param>
    private void Change(Setting setting)
    {
        switch (setting)
        {
            case SwitchSetting item: item.IsOn = !item.IsOn; break;
            case ChoiceSetting item: item.Selected = item.Options.First(option => option != item.Selected); break;
            case ThemeSetting item: item.Selected = "Dark"; break;
            case FolderSetting item: item.Path = _folder; break;
            case LimitSetting item: (item.Limit, item.IsOn) = (75, !item.IsOn); break;
            case ReadingSetting item: (item.Interval, item.Types[^1].IsOn) = ("Every 2 seconds", !item.Types[^1].IsOn); break;
            default: Assert.Fail($"{setting.Title} is not checked."); break;
        }
    }

    /// <summary>Writes the value of a setting for a comparison.</summary>
    /// <param name="setting">The setting.</param>
    /// <returns>Its title and value.</returns>
    private static string Describe(Setting setting) => $"{setting.Title}: " + setting switch
    {
        SwitchSetting item => $"{item.IsOn}",
        ChoiceSetting item => item.Selected,
        ThemeSetting item => item.Selected,
        FolderSetting item => item.Path,
        LimitSetting item => $"{item.Limit} {item.IsOn}",
        ReadingSetting item => $"{item.Interval} {string.Join(' ', item.Types.Select(type => type.IsOn))}",
        _ => string.Empty,
    };

    /// <summary>Starts Miru with the file.</summary>
    /// <returns>The application.</returns>
    private MainViewModel Start() => new(options => new FakeCollector(options), new SettingsFile(File));

    /// <summary>Writes the file as if it was there before.</summary>
    /// <param name="text">What is in it.</param>
    private void Write(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, text);
    }
}
