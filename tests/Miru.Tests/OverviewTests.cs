using Vaporsoft.Miru.ViewModels;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks the front page and the load.</summary>
public sealed class OverviewTests
{
    /// <summary>The application.</summary>
    private readonly MainViewModel _main = SampleApplication.Create();

    /// <summary>The numbers at the top.</summary>
    private IEnumerable<string> Stats => _main.Overview.Stats.Select(stat => $"{stat.Label}: {stat.Value} {stat.Unit}".TrimEnd() + $" ({stat.Detail})");

    /// <summary>The numbers at the top come from the readings.</summary>
    [Fact]
    public void StatsAreRead()
    {
        _main.Show(SampleComputer.Snapshot);
        Assert.Equal("WORKSTATION-01", _main.Name);
        Assert.Equal(
            [
                "Processor: 34 % (4,501 MHz\n32 threads)",
                "Memory: 53 % (16.5 GB of 31.2 GB)",
                "Page file: 717 MB (Of 4.8 GB)",
                "Processes: 5 (Largest is code.exe)",
                "Running for: 3 days 4 hours (Since 20 Dec, 10:14)",
            ],
            Stats);
    }

    /// <summary>A number that was not read is a dash, and nothing takes its place.</summary>
    [Fact]
    public void MissingStatsAreDashes()
    {
        Assert.All(_main.Overview.Stats, stat => Assert.Equal(("–", string.Empty), (stat.Value, stat.Detail)));
        _main.Show(new() { OperatingSystem = SampleComputer.Ok("/proc", new OperatingSystemSnapshot { SizeStoredInPagingFiles = 0 }) });
        Assert.Equal("Page file: – (None)", Stats.ElementAt(2));
    }

    /// <summary>The main components in short.</summary>
    [Fact]
    public void ComponentsAreRead()
    {
        _main.Show(SampleComputer.Snapshot);
        Assert.Equal(["cpu", "ram", "gpu", "mon", "disk", "net", "board"], _main.Overview.Components.Select(card => card.Kind.Id));
        Assert.All(_main.Overview.Components, card => Assert.Same(_main.Hardware.Pages.Single(page => page.Kind.Id == card.Kind.Id), card));
        Assert.Equal("Samsung SSD 990 PRO", _main.Overview.SystemDisk);
        var monitors = _main.Overview.Components.Single(card => card.Kind.Id == "mon");
        Assert.Equal(2, monitors.Parts.Count);
        Assert.False(_main.Overview.Components.Single(card => card.Kind.Id == "board").IsInventory);
        monitors.SelectedIndex = 1;
        Assert.Equal(monitors.Parts[1], monitors.CardTitle);
    }

    /// <summary>Absent readings do not invent a device.</summary>
    [Fact]
    public void MissingComponentsSayWhy()
    {
        Assert.All(_main.Overview.Components, card => Assert.Equal(("Reading\u2026", -1), (card.CardTitle, card.SelectedIndex)));
        _main.Settings.Readings.Single(reading => reading.Title == "Network").IsOn = false;
        Assert.Equal("Turned off", _main.Overview.Components.Single(card => card.Kind.Id == "net").CardTitle);
    }

    /// <summary>Virtual adapters are separate inventory entries; none are monitors.</summary>
    [Fact]
    public void VirtualDisplaysAreNotMonitors()
    {
        _main.Show(new() { VideoControllers = SampleComputer.Ok("GPU", new VideoControllerSnapshot[] { new() { Name = "Virtual Display" }, new() { Name = "NVIDIA GeForce RTX 4080", AdapterRam = 1 } }) });
        var graphics = _main.Overview.Components.Single(card => card.Kind.Id == "gpu");
        Assert.Equal(2, graphics.Parts.Count);
        Assert.Equal("Virtual Display", graphics.CardTitle);
        graphics.SelectedIndex = 1;
        Assert.Equal("NVIDIA GeForce RTX 4080", graphics.CardTitle);
        Assert.Empty(_main.Overview.Components.Single(card => card.Kind.Id == "mon").Parts);
    }

    /// <summary>The boot partition identifies a drive; the first drive is never a fallback.</summary>
    [Fact]
    public void SystemDiskNeedsBootEvidence()
    {
        _main.Show(new() { DiskDrives = SampleComputer.Snapshot.DiskDrives });
        Assert.Equal("Reading\u2026", _main.Overview.SystemDisk);
        _main.Show(new() { DiskPartitions = SampleComputer.Ok("Partitions", new DiskPartitionSnapshot[] { new() { DiskIndex = 0 } }) });
        Assert.Equal("Unknown", _main.Overview.SystemDisk);
        _main.Show(new() { DiskPartitions = SampleComputer.Ok("Partitions", new DiskPartitionSnapshot[] { new() { BootPartition = true } }) });
        Assert.Equal("Unknown", _main.Overview.SystemDisk);
        _main.Show(new() { DiskPartitions = SampleComputer.Ok("Partitions", new DiskPartitionSnapshot[] { new() { BootPartition = true, DiskIndex = 1 } }) });
        Assert.Equal("WD_BLACK SN850X", _main.Overview.SystemDisk);
        _main.Settings.Readings.SelectMany(reading => reading.Types).Single(type => type.Type == SnapshotTypes.DiskPartitions).IsOn = false;
        Assert.Equal("Turned off", _main.Overview.SystemDisk);
    }

    /// <summary>Volumes that Windows keeps for itself are left out.</summary>
    [Fact]
    public void HiddenVolumesAreLeftOut()
    {
        _main.Show(new()
        {
            Volumes = SampleComputer.Ok("Win32_Volume", new VolumeSnapshot[]
            {
                new() { Name = @"\\?\Volume{0}\", Capacity = 100, FreeSpace = 1 },
                SampleComputer.Volume("C", "System", 100, 25, "NTFS"),
                new() { Name = @"D:\", DriveLetter = "D:" },
            }),
        });
        Assert.Equal([("C:", 75.0)], _main.Overview.Volumes.Select(meter => (meter.Volume.Name, meter.Volume.Used)));
    }

    /// <summary>The volumes are in the order of their names, whatever the system answers.</summary>
    [Fact]
    public void VolumesAreInOrder()
    {
        _main.Show(new() { Volumes = SampleComputer.Ok("Win32_Volume", new[] { SampleComputer.Volume("S", "Media", 100, 25, "NTFS"), SampleComputer.Volume("C", "System", 100, 25, "NTFS") }) });
        Assert.Equal(["C:", "S:"], _main.Overview.Volumes.Select(meter => meter.Volume.Name));
    }

    /// <summary>Without volumes, the front page says why.</summary>
    [Fact]
    public void MissingVolumesSayWhy()
    {
        Assert.Equal("Reading…", _main.Overview.VolumeStatus);
        _main.Settings.Readings.Single(reading => reading.Title == "Storage").IsOn = false;
        Assert.Equal("Turned off", _main.Overview.VolumeStatus);
    }

    /// <summary>The seal means that everything was read.</summary>
    [Fact]
    public void SealNeedsEverything()
    {
        Assert.False(_main.Overview.IsComplete);
        _main.Show(SampleComputer.Snapshot);
        Assert.False(_main.Overview.IsComplete);
        _main.Show(new() { ThermalZones = SampleComputer.Ok("MSAcpi_ThermalZoneTemperature", Array.Empty<ThermalZoneSnapshot>()) });
        Assert.True(_main.Overview.IsComplete);

        _main.Show(new() { Processes = SnapshotResult<ProcessSnapshot[]>.Fail("Processes", "Failed", 1) });
        Assert.False(_main.Overview.IsComplete);
        _main.Show(new() { Processes = SnapshotResult<ProcessSnapshot[]>.Ok([], "Processes", 1, ["Incomplete"]) });
        Assert.False(_main.Overview.IsComplete);
        _main.Settings.Readings.SelectMany(group => group.Types).Single(type => type.Type == SnapshotTypes.Processes).IsOn = false;
        Assert.True(_main.Overview.IsComplete);
        _main.Show(new() { ThermalZones = SnapshotResult<ThermalZoneSnapshot[]>.Unsupported("Thermal zones", "Unavailable", 1) });
        Assert.False(_main.Overview.IsComplete);
        foreach (var group in _main.Settings.Readings)
        {
            group.IsOn = false;
        }

        Assert.False(_main.Overview.IsComplete);
    }

    /// <summary>The chart shows the last minute, and starts again when nothing is read.</summary>
    [Fact]
    public void ChartShowsAMinute()
    {
        for (var second = 0; second <= 90; second++)
        {
            _main.Show(SampleComputer.Load(second, second, 50));
        }

        Assert.Equal((30, 90), (_main.Live.Samples[0].Processor, _main.Live.Processor));
        Assert.Equal(61, _main.Live.Samples.Count);
        Assert.Equal(Enumerable.Range(30, 61).Select(value => (double)value), _main.Live.ProcessorLine);

        _main.Settings.Readings.Single(reading => reading.Title == "Hardware").IsOn = false;
        _main.Settings.Readings.Single(reading => reading.Title == "System").IsOn = false;
        Assert.Empty(_main.Live.Samples);
        Assert.Empty(_main.Live.ProcessorLine);
        Assert.Null(_main.Live.Processor);
    }

    /// <summary>Turning off one load clears its number and history at once, keeping the other load.</summary>
    /// <param name="disabled">The reading to turn off.</param>
    [Theory]
    [InlineData(SnapshotTypes.OperatingSystem)]
    [InlineData(SnapshotTypes.Processors)]
    public void OnlyDisabledLoadDisappears(SnapshotTypes disabled)
    {
        _main.Show(SampleComputer.Load(0, 20, 70));
        _main.Show(SampleComputer.Load(1, 30, 85));
        var type = _main.Settings.Readings.SelectMany(reading => reading.Types).Single(type => type.Type == disabled);
        type.IsOn = false;

        var memoryOff = disabled == SnapshotTypes.OperatingSystem;
        var live = _main.Live;
        Assert.Null(memoryOff ? live.Memory : live.Processor);
        Assert.Equal("–", _main.Overview.Stats[memoryOff ? 1 : 0].Value);
        Assert.All(memoryOff ? live.MemoryLine : live.ProcessorLine, value => Assert.True(double.IsNaN(value)));
        Assert.Equal(memoryOff ? 30 : 85, memoryOff ? live.Processor : live.Memory);
        double[] expected = memoryOff ? [20, 30] : [70, 85];
        Assert.Equal(expected, (memoryOff ? live.ProcessorLine : live.MemoryLine).TakeLast(2));

        type.IsOn = true;
        Assert.Null(memoryOff ? live.Memory : live.Processor);
        _main.Show(SampleComputer.Load(2, 40, 90));
        Assert.Equal((40, 90), (live.Processor, live.Memory));
    }

    /// <summary>The chart has a value for every second, also when the load is read less often. A pause leaves a gap.</summary>
    [Fact]
    public void ChartIsEvenInTime()
    {
        _main.Show(SampleComputer.Load(0, 80, 50));
        _main.Show(SampleComputer.Load(30, 10, 50));
        _main.Show(SampleComputer.Load(35, 60, 50));
        Assert.Equal([double.NaN, 10, 20, 30, 40, 50, 60], _main.Live.ProcessorLine.TakeLast(7));
        Assert.Equal([double.NaN, 80, double.NaN], _main.Live.ProcessorLine.Skip(24).Take(3));
        Assert.Equal(61, _main.Live.MemoryLine.Count);
    }

    /// <summary>Two normal battery samples make a line while a missed interval still leaves a gap.</summary>
    [Fact]
    public void ChartRespectsTheBatterySchedule()
    {
        var live = new LiveReadings();
        var cadence = TimeSpan.FromSeconds(30);
        live.Show(SampleComputer.Load(0, 20, 70), SnapshotTypes.All, cadence);
        live.Show(SampleComputer.Load(30, 80, 40), SnapshotTypes.All, cadence);
        Assert.Equal(50, live.ProcessorLine[^16]);
        live.Show(SampleComputer.Load(75, 40, 50), SnapshotTypes.All, cadence);
        Assert.True(double.IsNaN(live.ProcessorLine[^16]));
    }

    /// <summary>A system that does not tell the load of the processor shows only the memory.</summary>
    [Fact]
    public void ProcessorLoadCanBeMissing()
    {
        _main.Show(new() { Processors = SampleComputer.Ok("/proc/cpuinfo", new ProcessorSnapshot[] { new() }), OperatingSystem = SampleComputer.Load(0, 0, 40).OperatingSystem });
        Assert.Equal((null, 40), (_main.Live.Processor, _main.Live.Memory));
        Assert.Equal("–", _main.Overview.Stats[0].Value);
    }
}
