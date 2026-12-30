using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks what Miru notices.</summary>
public sealed class AlertTests
{
    /// <summary>The application.</summary>
    private readonly MainViewModel _main = SampleApplication.Create();

    /// <summary>The titles of the alerts, newest first.</summary>
    private IEnumerable<string> Titles => _main.Alerts.Select(alert => alert.Title);

    /// <summary>A volume over its limit gives one alert, and another one only after it was under the limit.</summary>
    [Fact]
    public void VolumesAlertOnce()
    {
        ShowVolume(free: 50);
        Assert.Empty(_main.Alerts);
        ShowVolume(free: 10);
        ShowVolume(free: 9);
        Assert.Equal(["C: is 90% full"], Titles);
        Assert.Equal(1, _main.NewAlerts);

        ShowVolume(free: 50);
        ShowVolume(free: 5);
        Assert.Equal(["C: is 95% full", "C: is 90% full"], Titles);
    }

    /// <summary>An alert that is turned off is not sent.</summary>
    [Fact]
    public void AlertsCanBeTurnedOff()
    {
        _main.Settings.VolumeLimit.IsOn = false;
        ShowVolume(free: 1);
        Assert.Empty(_main.Alerts);
    }

    /// <summary>A high load gives an alert only when it lasts longer than a minute.</summary>
    [Fact]
    public void LoadAlertsAfterAMinute()
    {
        for (var second = 0; second < 60; second += 5)
        {
            _main.Show(SampleComputer.Load(second, 95, 50));
        }

        Assert.Empty(_main.Alerts);
        _main.Show(SampleComputer.Load(61, 95, 50));
        _main.Show(SampleComputer.Load(62, 95, 50));
        Assert.Equal(["The processor load is above 90%"], Titles);
    }

    /// <summary>A high load is also noticed on battery, when it is read less often.</summary>
    [Fact]
    public void LoadAlertsWhenReadSlowly()
    {
        _main.Show(SampleComputer.Load(0, 95, 50));
        _main.Show(SampleComputer.Load(60.2, 95, 50));
        Assert.Equal(["The processor load is above 90%"], Titles);
    }

    /// <summary>A short drop, or a pause in reading, starts the minute again.</summary>
    /// <param name="second">When the next high load is read.</param>
    /// <param name="load">The load halfway, or 0 for no reading.</param>
    [Theory]
    [InlineData(61, 20)]
    [InlineData(600, 95)]
    public void MinuteStartsAgain(double second, double load)
    {
        _main.Show(SampleComputer.Load(0, 95, 50));
        _main.Show(SampleComputer.Load(5, load, 50));
        _main.Show(SampleComputer.Load(second, 95, 50));
        Assert.Empty(_main.Alerts);
    }

    /// <summary>A disk that comes or goes gives an alert. The first reading does not.</summary>
    [Fact]
    public void DisksComeAndGo()
    {
        ShowDisks("Samsung SSD 990 PRO");
        Assert.Empty(_main.Alerts);
        ShowDisks("Samsung SSD 990 PRO", "Seagate Expansion");
        ShowDisks("Samsung SSD 990 PRO");
        Assert.Equal(["Seagate Expansion was removed", "Seagate Expansion was added"], Titles);
    }

    /// <summary>A replacement in the same numbered slot is still a different device.</summary>
    [Fact]
    public void ChangedModelInSameSlotIsReported()
    {
        ShowDisks("Old disk");
        ShowDisks("New disk");
        Assert.Contains("Old disk was removed", Titles);
        Assert.Contains("New disk was added", Titles);
    }

    /// <summary>Partial readings do not prove that hardware disappeared or subsequently came back.</summary>
    [Fact]
    public void PartialInventoryDoesNotRaiseAlerts()
    {
        ShowDisks("Primary", "Extra");
        var atStart = Titles.ToArray();
        _main.Show(new() { DiskDrives = SnapshotResult<DiskDriveSnapshot[]>.Ok([], "Disk", 1, ["Access denied"]) });
        ShowDisks("Primary", "Extra");
        Assert.Equal(atStart, Titles);
    }

    /// <summary>A reading that failed does not mean that the disks are gone.</summary>
    [Fact]
    public void FailuresAreNotChanges()
    {
        ShowDisks("Samsung SSD 990 PRO");
        _main.Show(new() { DiskDrives = SnapshotResult<DiskDriveSnapshot[]>.Fail("WMI", "The RPC server is unavailable.", 1) });
        ShowDisks("Samsung SSD 990 PRO");
        Assert.Empty(_main.Alerts);
    }

    /// <summary>A network that connects or disconnects gives an alert. A virtual one does not.</summary>
    [Fact]
    public void NetworksConnectAndDisconnect()
    {
        ShowNetwork(NetConnectionStatus.Connected);
        ShowNetwork(NetConnectionStatus.MediaDisconnected);
        ShowNetwork(NetConnectionStatus.Connected);
        Assert.Equal(["Ethernet connected", "Ethernet disconnected"], Titles);

        ShowNetwork(NetConnectionStatus.MediaDisconnected, isPhysical: false);
        Assert.Equal(2, _main.Alerts.Count);
    }

    /// <summary>Old alerts make room for new ones.</summary>
    [Fact]
    public void OnlyTheLatestAreKept()
    {
        for (var i = 0; i < 40; i++)
        {
            ShowDisks("One");
            ShowDisks("One", "Two");
        }

        Assert.Equal(50, _main.Alerts.Count);
    }

    /// <summary>The list under the bell marks every alert as read, and the dot on the bell follows.</summary>
    [AvaloniaFact]
    public void AlertsCanBeRead()
    {
        ShowVolume(free: 1);
        ShowNetwork(NetConnectionStatus.Connected);
        ShowNetwork(NetConnectionStatus.MediaDisconnected);
        var view = new AlertsView();
        var window = new Window { Content = view, DataContext = _main };
        window.Show();
        Assert.Equal(2, _main.NewAlerts);

        view.MarkAllRead();
        Assert.Equal((2, 0), (_main.Alerts.Count, _main.NewAlerts));
        ShowNetwork(NetConnectionStatus.Connected);
        Assert.Equal(1, _main.NewAlerts);
        window.Close();
    }

    /// <summary>A limit is a warning, and a change is only information.</summary>
    [Fact]
    public void AlertsTellHowImportantTheyAre()
    {
        ShowVolume(free: 1);
        ShowNetwork(NetConnectionStatus.Connected);
        ShowNetwork(NetConnectionStatus.MediaDisconnected);
        Assert.Equal([StatusKind.Info, StatusKind.Warn], _main.Alerts.Select(alert => alert.Kind));
    }

    /// <summary>Shows a volume of 100 GB.</summary>
    /// <param name="free">The free space in gigabytes.</param>
    private void ShowVolume(ulong free) =>
        _main.Show(new() { Volumes = SampleComputer.Ok("Win32_Volume", new[] { SampleComputer.Volume("C", "System", 100, free, "NTFS") }) });

    /// <summary>Shows disks.</summary>
    /// <param name="models">Their models.</param>
    private void ShowDisks(params string[] models) => _main.Show(new()
    {
        DiskDrives = SampleComputer.Ok("Win32_DiskDrive", models.Select((model, i) => SampleComputer.Disk((uint)i, model, 1, "USB", "External", "1", 1, 1)).ToArray()),
    });

    /// <summary>Shows one network.</summary>
    /// <param name="status">Whether it is connected.</param>
    /// <param name="isPhysical">Whether it has hardware.</param>
    private void ShowNetwork(NetConnectionStatus status, bool isPhysical = true) => _main.Show(new()
    {
        NetworkAdapters = SampleComputer.Ok("Win32_NetworkAdapter", new NetworkAdapterSnapshot[] { new() { Name = "Intel I225-V", NetConnectionId = "Ethernet", NetConnectionStatus = status, PhysicalAdapter = isPhysical } }),
    });
}
