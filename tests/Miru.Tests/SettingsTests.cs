using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks that settings work together and that the other pages follow them.</summary>
public sealed class SettingsTests
{
    /// <summary>The application.</summary>
    private readonly MainViewModel _main = SampleApplication.Show();

    /// <summary>The settings.</summary>
    private AppSettings Settings => _main.Settings;

    /// <summary>The first page of the settings.</summary>
    private SettingsPage ReadingPage => Settings.Pages[0];

    /// <summary>A category shows whether all, some or none of its types are read.</summary>
    [Fact]
    public void CategoryFollowsItsTypes()
    {
        var network = Settings.Readings.Single(reading => reading.Title == "Network");
        Assert.True(network.IsOn);

        network.Types[0].IsOn = false;
        Assert.Null(network.IsOn);
        Assert.Equal("1 of 2", network.Count);

        network.IsOn = false;
        Assert.False(network.IsRead);
        Assert.All(network.Types, type => Assert.False(type.IsOn));
    }

    /// <summary>The sidebar tells how many types are read.</summary>
    [Fact]
    public void SidebarFollowsThePage()
    {
        Assert.Equal("25 of 26", ReadingPage.Summary);
        Settings.Readings[0].IsOn = false;
        Assert.Equal("18 of 26", ReadingPage.Summary);
    }

    /// <summary>Reset brings back every value on the page, and leaves other pages alone.</summary>
    [Fact]
    public void ResetChangesOnlyItsPage()
    {
        Settings.Readings[0].IsOn = false;
        Settings.Readings[0].Interval = "Every second";
        Settings.ProcessorLimit.Limit = 70;

        ReadingPage.ResetCommand.Execute(null);

        Assert.Equal("25 of 26", ReadingPage.Summary);
        Assert.Equal("Every hour", Settings.Readings[0].Interval);
        Assert.Equal(70, Settings.ProcessorLimit.Limit);
    }

    /// <summary>A search finds a page by what is on it.</summary>
    /// <param name="query">What the user types.</param>
    /// <param name="page">The page.</param>
    [Theory]
    [InlineData("dark", "Appearance")]
    [InlineData("battery", "Background")]
    [InlineData("serial", "Privacy")]
    [InlineData("printers", "What is read")]
    public void SearchFindsThePage(string query, string page)
    {
        _main.SettingsPages.Nav.Query = query;
        Assert.Contains(_main.SettingsPages.Nav.Visible, item => item.Name == page);
        Assert.True(_main.SettingsPages.Nav.Visible.Count < Settings.Pages.Count);
    }

    /// <summary>Private values are hidden until the user shows them, and a search never finds them.</summary>
    [Fact]
    public void PrivateValuesAreHidden()
    {
        var page = _main.Hardware.Pages.First(page => page.Kind.Items.Any(item => item.Shared.Any(value => value.IsPrivate)));
        var value = page.Kind.Items[0].Shared.First(value => value.IsPrivate);

        Assert.Equal("Hidden", page.Shared.First(row => row.Name == value.Label).Value);
        Settings.HideIdentifiers.IsOn = false;
        Assert.Equal(value.Value, page.Shared.First(row => row.Name == value.Label).Value);

        _main.Hardware.Nav.Query = value.Value;
        Assert.Empty(_main.Hardware.Nav.Visible);
    }

    /// <summary>The command line setting covers processes. Startup commands and service paths have their own fields.</summary>
    [Fact]
    public void CommandLinePrivacyIsScopedToProcesses()
    {
        var snapshot = new MachineSnapshot
        {
            Processes = SampleComputer.Ok("Processes", new ProcessSnapshot[] { new() { CommandLine = "private process command" } }),
            StartupCommands = SampleComputer.Ok("Startup", new StartupCommandSnapshot[] { new() { Command = "startup command" } }),
            Services = SampleComputer.Ok("Services", new ServiceSnapshot[] { new() { PathName = "service path" } }),
        };
        Assert.True(Settings.HideCommandLines.IsOn);
        Assert.Contains("process", Settings.HideCommandLines.Title, StringComparison.Ordinal);
        var saved = MachineSnapshot.FromJson(SnapshotJson.Write(snapshot, Settings));
        Assert.Equal("Hidden", Assert.Single(saved.Processes!.Data!).CommandLine);
        Assert.Equal("startup command", Assert.Single(saved.StartupCommands!.Data!).Command);
        Assert.Equal("service path", Assert.Single(saved.Services!.Data!).PathName);
    }

    /// <summary>Identifiers are also hidden inside other values, such as the port of a printer.</summary>
    [Fact]
    public void IdentifiersInsideValuesAreHidden()
    {
        const string Port = "App_S-1-5-21-1111111111-2222222222-3333333333-1001";
        _main.Show(new() { Printers = SampleComputer.Ok("Win32_Printer", new PrinterSnapshot[] { new() { Name = "Notes", PortName = Port } }) });
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "prn");
        Assert.Contains(page.Shared, row => row.Value == "App_Hidden");
        Settings.HideIdentifiers.IsOn = false;
        Assert.Contains(page.Shared, row => row.Value == Port);
    }

    /// <summary>Hardware shows the property names of the library when the user asks for them.</summary>
    [Fact]
    public void NamesFollowTheSetting()
    {
        var page = Assert.IsType<HardwarePage>(_main.Hardware.Nav.Current);
        Settings.ValueNames.Selected = "Properties";
        Assert.Equal(page.Kind.Items[0].Shared.Select(value => value.Property), page.Shared.Select(row => row.Name));
    }

    /// <summary>A volume is marked when it is fuller than the limit.</summary>
    [Fact]
    public void VolumesFollowTheLimit()
    {
        Settings.VolumeLimit.Limit = 90;
        Assert.DoesNotContain(_main.Overview.Volumes, meter => meter.IsOverLimit);
        Settings.VolumeLimit.Limit = 70;
        Assert.Equal("C:", Assert.Single(_main.Overview.Volumes, meter => meter.IsOverLimit).Volume.Name);
        Settings.VolumeLimit.IsOn = false;
        Assert.DoesNotContain(_main.Overview.Volumes, meter => meter.IsOverLimit);
    }

    /// <summary>Environment variables have their own setting, and hide at once, also while reading is paused.</summary>
    [Fact]
    public void VariablesHideAtOnce()
    {
        Settings.Readings.Single(reading => reading.Title == "System").IsOn = true;
        _main.Show(SampleComputer.Snapshot);
        var row = _main.Hardware.Pages.Single(page => page.Kind.Id == "variables").Shared;
        Assert.Equal("Hidden", row[0].Value);
        Settings.HideVariables.IsOn = false;
        Assert.Equal(@"C:\Windows\system32\cmd.exe", row[0].Value);
        _main.Live.IsPaused = true;
        Settings.HideVariables.IsOn = true;
        Assert.Equal("Hidden", row[0].Value);
    }

    /// <summary>The categories are those of the library, with every type once.</summary>
    [Fact]
    public void CategoriesFollowTheLibrary() => Assert.Equal(
        [SnapshotTypes.Hardware, SnapshotTypes.Sensors, SnapshotTypes.Storage, SnapshotTypes.Network, SnapshotTypes.Peripherals, SnapshotTypes.System, SnapshotTypes.Software],
        Settings.Readings.Select(reading => reading.AllTypes));

    /// <summary>Nothing in the settings says that the values are a sample.</summary>
    [Fact]
    public void NothingSaysSample()
    {
        _main.SettingsPages.Nav.Query = "sample";
        Assert.Empty(_main.SettingsPages.Nav.Visible);
    }
}
