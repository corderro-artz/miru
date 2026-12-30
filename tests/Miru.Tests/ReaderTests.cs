using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks that Miru reads what the settings ask for, and nothing else.</summary>
public sealed class ReaderTests
{
    /// <summary>Every collector that the application created.</summary>
    private readonly List<FakeCollector> _collectors = [];

    /// <summary>The application.</summary>
    private readonly MainViewModel _main;

    /// <summary>Starts to read.</summary>
    public ReaderTests()
    {
        _main = new(options =>
        {
            _collectors.Add(new(options));
            return _collectors[^1];
        });
        _main.Reader.Start();
    }

    /// <summary>The settings.</summary>
    private AppSettings Settings => _main.Settings;

    /// <summary>The collectors that are reading.</summary>
    private IEnumerable<FakeCollector> Active => _collectors.Where(collector => collector.IsActive);

    /// <summary>Every category is read at its own interval, and the load at a shorter one.</summary>
    [AvaloniaFact]
    public void CategoriesHaveTheirIntervals()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), Reading(SnapshotTypes.Processors | SnapshotTypes.OperatingSystem).Interval);
        Assert.Equal(TimeSpan.FromHours(1), Reading(SnapshotTypes.Hardware & ~SnapshotTypes.Processors).Interval);
        Assert.Equal(TimeSpan.FromSeconds(5), Reading(SnapshotTypes.Software).Interval);
        Assert.Equal(SnapshotTypes.All & ~SnapshotTypes.EnvironmentVariables, Active.Aggregate(SnapshotTypes.None, (all, collector) => all | collector.Options.Types));
    }

    /// <summary>A new interval starts only its own category again.</summary>
    [AvaloniaFact]
    public void IntervalChangesOneCategory()
    {
        var before = Active.ToList();
        Category("Network").Interval = "Every hour";
        Assert.Equal(TimeSpan.FromHours(1), Reading(SnapshotTypes.Network).Interval);
        Assert.Single(before, collector => !collector.IsActive);

        Category("Network").Interval = "Once at the start";
        Assert.Null(Reading(SnapshotTypes.Network).Interval);
    }

    /// <summary>A type that is turned off is no longer read, and its page says so.</summary>
    [AvaloniaFact]
    public void TypesCanBeTurnedOff()
    {
        var page = Page("snd");
        Assert.Equal(ReadState.Waiting, page.Kind.State);
        _main.Show(SampleComputer.Snapshot);
        Assert.Equal(ReadState.Complete, page.Kind.State);

        var type = Category("Peripherals").Types.Single(type => type.Type == SnapshotTypes.SoundDevices);
        type.IsOn = false;
        Assert.Equal(ReadState.Off, page.Kind.State);
        Assert.Equal(SnapshotTypes.DesktopMonitors | SnapshotTypes.Printers, Reading(SnapshotTypes.Printers).Options.Types);

        type.IsOn = true;
        Assert.Equal(ReadState.Waiting, page.Kind.State);
    }

    /// <summary>A category that is turned off with one click starts and stops only once.</summary>
    [AvaloniaFact]
    public void CategoryChangesOnce()
    {
        var count = _collectors.Count;
        Category("Storage").IsOn = false;
        Assert.DoesNotContain(Active, collector => (collector.Options.Types & SnapshotTypes.Storage) != 0);
        Category("Storage").IsOn = true;
        Assert.Equal(count + 1, _collectors.Count);
    }

    /// <summary>Pause stops every reading, and continue starts them again.</summary>
    [AvaloniaFact]
    public void PauseStopsReading()
    {
        var count = Active.Count();
        _main.Live.IsPaused = true;
        Assert.Empty(Active);
        _main.Live.IsPaused = false;
        Assert.Equal(count, Active.Count());
    }

    /// <summary>Processes are only read while a window can show them.</summary>
    [AvaloniaFact]
    public void TrayReadsLess()
    {
        _main.Reader.IsWindowOpen = false;
        Assert.DoesNotContain(Active, collector => collector.Options.Types.HasFlag(SnapshotTypes.Processes));
        Assert.Contains(Active, collector => collector.Options.Types.HasFlag(SnapshotTypes.Volumes));
        _main.Reader.IsWindowOpen = true;
        Assert.Contains(Active, collector => collector.Options.Types.HasFlag(SnapshotTypes.Processes));
    }

    /// <summary>On battery, short intervals become longer and long ones stay as they are. On power, everything is as before.</summary>
    [AvaloniaFact]
    public void BatteryReadsLess()
    {
        ShowBattery(BatteryStatus.Discharging);
        Assert.Equal(TimeSpan.FromSeconds(30), Reading(SnapshotTypes.Processors).Interval);
        Assert.Equal(TimeSpan.FromSeconds(30), Reading(SnapshotTypes.Batteries).Interval);
        Assert.Equal(TimeSpan.FromMinutes(1), Reading(SnapshotTypes.Volumes).Interval);
        Assert.Equal("every 30 seconds, on battery", _main.Reader.LoadPace);

        Settings.BatteryInterval.Selected = "Every minute";
        Assert.Equal(TimeSpan.FromMinutes(1), Reading(SnapshotTypes.Processors).Interval);
        Settings.SlowOnBattery.IsOn = false;
        Assert.Equal(TimeSpan.FromSeconds(1), Reading(SnapshotTypes.Processors).Interval);
        Settings.SlowOnBattery.IsOn = true;

        ShowBattery(BatteryStatus.Charging);
        Assert.Equal(TimeSpan.FromSeconds(1), Reading(SnapshotTypes.Processors).Interval);
        Assert.Equal("every second", _main.Reader.LoadPace);
    }

    /// <summary>Without readings of the battery, Miru cannot know that it is in use.</summary>
    [AvaloniaFact]
    public void UnknownBatteryChangesNothing()
    {
        ShowBattery(BatteryStatus.Low);
        Category("Sensors").IsOn = false;
        Assert.Equal(TimeSpan.FromSeconds(1), Reading(SnapshotTypes.Processors).Interval);
    }

    /// <summary>A category that is read once stays that way on battery.</summary>
    [AvaloniaFact]
    public void BatteryDoesNotRepeatWhatIsReadOnce()
    {
        Category("Network").Interval = "Once at the start";
        ShowBattery(BatteryStatus.Discharging);
        Assert.Null(Reading(SnapshotTypes.Network).Interval);
    }

    /// <summary>Hidden values are not even read.</summary>
    [AvaloniaFact]
    public void HiddenValuesAreNotRead()
    {
        Category("System").IsOn = true;
        Assert.All(Active, collector => Assert.False(collector.Options.IncludeEnvironmentValues || collector.Options.IncludeProcessCommandLines));

        Settings.HideVariables.IsOn = false;
        Settings.HideCommandLines.IsOn = false;
        Assert.True(Reading(SnapshotTypes.EnvironmentVariables).Options.IncludeEnvironmentValues);
        Assert.True(Reading(SnapshotTypes.Processes).Options.IncludeProcessCommandLines);
    }

    /// <summary>What arrives is shown, in every place at once.</summary>
    [AvaloniaFact]
    public void ReadingsArrive()
    {
        Reading(SnapshotTypes.Processors).Send(SampleComputer.Load(0, 12, 50));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((12, 50), (_main.Live.Processor, _main.Live.Memory));
        Assert.Equal("12", _main.Overview.Stats[0].Value);
        Assert.Contains(Page("cpu").Kind.Items[0].Shared, value => value is { Label: "Load", Value: "12%" });
    }

    /// <summary>Miru asks for administrator rights only when the user wants it, and only for one page.</summary>
    [AvaloniaFact]
    public void AdministratorReadsOnce()
    {
        var page = Page("temp");
        _main.Show(SampleComputer.Snapshot);
        Assert.True(page.OffersAdministrator);
        Assert.DoesNotContain(_collectors, collector => collector.Options.RequestElevation);

        page.ReadAsAdministratorCommand.Execute(null);
        var collector = _collectors[^1];
        Assert.True(collector is { CheckedHelper: true, Options.RequestElevation: true, Interval: null });
        Assert.Equal(SnapshotTypes.ThermalZones, collector.Options.Types);

        collector.Send(new() { ThermalZones = SampleComputer.Ok("MSAcpi_ThermalZoneTemperature", new ThermalZoneSnapshot[] { new() { InstanceName = "CPU", CurrentTemperature = 3271 } }) });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("54 °C", page.Summary);

        // The next reading has the rights of the user again. It must not hide what the administrator saw.
        _main.Show(SampleComputer.Snapshot);
        Assert.Equal((ReadState.Partial, "54 °C"), (page.Kind.State, page.Summary));
        Assert.True(page.OffersAdministrator);
    }

    /// <summary>Shows a battery.</summary>
    /// <param name="status">What it is doing.</param>
    private void ShowBattery(BatteryStatus status) =>
        _main.Show(new() { Batteries = SampleComputer.Ok("Win32_Battery", new BatterySnapshot[] { new() { Name = "Battery", BatteryStatus = status } }) });

    /// <summary>Finds a category in the settings.</summary>
    /// <param name="title">Its name.</param>
    /// <returns>The category.</returns>
    private ReadingSetting Category(string title) => Settings.Readings.Single(reading => reading.Title == title);

    /// <summary>Finds a page with hardware.</summary>
    /// <param name="id">The kind.</param>
    /// <returns>The page.</returns>
    private HardwarePage Page(string id) => _main.Hardware.Pages.Single(page => page.Kind.Id == id);

    /// <summary>Finds the collector that is reading some types.</summary>
    /// <param name="types">The types.</param>
    /// <returns>The collector.</returns>
    private FakeCollector Reading(SnapshotTypes types) => Active.Single(collector => (collector.Options.Types & types) != 0);
}
