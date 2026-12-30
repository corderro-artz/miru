using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.Reading;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>The application: its pages, alerts and settings. All windows share it.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    /// <summary>How many alerts are kept.</summary>
    private const int KeptAlerts = 50;

    /// <summary>The pages, in the order of the tabs.</summary>
    private readonly object[] _pages;

    /// <summary>Notices what is worth an alert.</summary>
    private readonly AlertWatcher _watcher;

    /// <summary>Saves snapshots, or null if none are saved.</summary>
    private readonly SnapshotRecorder? _recorder;

    /// <summary>False in review mode: only a user's explicit save may write to its folder.</summary>
    private readonly bool _allowScheduledSnapshots;

    /// <summary>The latest result of each type.</summary>
    private MachineSnapshot _all = new();

    /// <summary>Creates the pages. They fill when the reader starts.</summary>
    /// <param name="create">Creates a collector of the Akira library.</param>
    /// <param name="file">The file that keeps the settings, or null to forget them.</param>
    /// <param name="snapshots">The folder for snapshots until the user chooses another one, or null to save none.</param>
    /// <param name="signIn">The entry that starts Miru when the user signs in, or null to leave it alone.</param>
    /// <param name="allowScheduledSnapshots">Whether the background timer may save.</param>
    public MainViewModel(
        Func<MachineSnapshotOptions, IMachineSnapshotCollector> create, SettingsFile? file = null, string? snapshots = null, SignInEntry? signIn = null,
        bool allowScheduledSnapshots = true)
    {
        _allowScheduledSnapshots = allowScheduledSnapshots;
        Settings = new(snapshots);
        Add(file?.Load(Settings));
        foreach (var setting in Settings.All)
        {
            setting.PropertyChanged += (_, _) => Add(file?.Save(Settings));
        }

        // The entry is also written at the start, because Miru can be in another folder than before.
        Add(signIn?.Set(Settings.StartAtSignIn.IsOn));
        Settings.StartAtSignIn.PropertyChanged += (_, _) => Add(signIn?.Set(Settings.StartAtSignIn.IsOn));

        Reader = new(Settings, create, Show);
        _watcher = new(Settings);
        var folder = snapshots is null ? null : new SnapshotFolder(() => Settings.SnapshotPath.Path, snapshots == SnapshotFolder.StandardPath ? SnapshotFolder.LegacyPath : null);
        _recorder = folder is null ? null : new(Settings, folder, Reader.ReadOnceAsync);
        Hardware = new(Settings, Reader.ReadAsAdministratorAsync);
        Settings.ShowSystemValues.PropertyChanged += (_, _) => Hardware.Show(_all);
        Processes = new(Settings, Reader.ReadAsAdministratorAsync);
        Overview = new(Live, Settings, Hardware.Pages);
        Snapshots = new(Settings, folder, SaveSnapshotNowAsync);
        _pages = [Overview, Hardware, Processes, Snapshots, SettingsPages = new(Settings)];
        PageIndex = Settings.StartPage.Options.ToList().IndexOf(Settings.StartPage.Selected);
        Page = _pages[PageIndex];

        Live.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LiveReadings.IsPaused))
            {
                Reader.IsPaused = Live.IsPaused;
            }
        };
        foreach (var reading in Settings.Readings)
        {
            // A type that was turned off leaves every page at once.
            reading.PropertyChanged += (_, _) => Show(new());
        }
    }

    /// <summary>Tells about new alerts.</summary>
    public event EventHandler<IReadOnlyList<AlertEntry>>? Noticed;

    /// <summary>Reads the computer.</summary>
    public MachineReader Reader { get; }

    /// <summary>The settings.</summary>
    public AppSettings Settings { get; }

    /// <summary>The load, and whether reading is paused.</summary>
    public LiveReadings Live { get; } = new();

    /// <summary>The front page.</summary>
    public OverviewViewModel Overview { get; }

    /// <summary>The page with all hardware.</summary>
    public HardwareViewModel Hardware { get; }

    /// <summary>The page with the processes.</summary>
    public ProcessesViewModel Processes { get; }

    /// <summary>The page with the saved snapshots.</summary>
    public SnapshotsViewModel Snapshots { get; }

    /// <summary>The page with the settings.</summary>
    public SettingsViewModel SettingsPages { get; }

    /// <summary>The name of the computer.</summary>
    [ObservableProperty]
    public partial string Name { get; private set; } = "This computer";

    /// <summary>What Miru noticed, newest first.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NewAlerts))]
    public partial IReadOnlyList<AlertEntry> Alerts { get; private set; } = [];

    /// <summary>How many alerts nobody has seen yet.</summary>
    public int NewAlerts => Alerts.Count(alert => !alert.IsRead);

    /// <summary>All navigable pages. The set of suitable startup pages is narrower.</summary>
    public static IReadOnlyList<string> PageNames { get; } = ["Overview", "Hardware", "Processes", "Snapshots", "Settings"];

    /// <summary>The number of the open tab.</summary>
    [ObservableProperty]
    public partial int PageIndex { get; set; }

    /// <summary>The open page.</summary>
    [ObservableProperty]
    public partial object Page { get; private set; }

    /// <summary>Shows a new reading on every page.</summary>
    /// <param name="snapshot">What was read. It can hold any types.</param>
    public void Show(MachineSnapshot snapshot)
    {
        var next = SnapshotMerge.Combine(new(), snapshot, Settings.Types);
        var alerts = _watcher.Look(_all, next);
        _all = SnapshotMerge.Combine(_all, next, Settings.Types);
        Name = _all.MachineName ?? Name;

        Live.Show(next, Settings.Types, Reader.LoadCadence);
        Hardware.Show(next);
        Processes.Show(_all.Processes);
        Overview.Show(_all);
        Add([.. alerts]);
        Reader.IsOnBattery = _all.Batteries?.Data?.Any(battery => battery.BatteryStatus is BatteryStatus.Discharging or BatteryStatus.Low or BatteryStatus.Critical) == true;
    }

    /// <summary>Saves a snapshot if it is time for one. While reading is paused, there is nothing to save.</summary>
    /// <param name="now">The moment.</param>
    /// <returns>A task that ends when the snapshot is saved.</returns>
    public async Task SaveSnapshotAsync(DateTimeOffset now)
    {
        if (_allowScheduledSnapshots && _recorder is not null && !Live.IsPaused)
        {
            Add(await _recorder.SaveIfDueAsync(now));
        }
    }

    /// <summary>Saves a snapshot because the user asks for it.</summary>
    /// <returns>The same reason presented on the page and in the alert history, or null on success.</returns>
    private async Task<AlertEntry?> SaveSnapshotNowAsync()
    {
        var now = DateTimeOffset.Now;
        var alert = Live.IsPaused ? Failed("Reading is paused. Choose Continue reading in the tray, then save again.")
            : _recorder is null ? Failed("This session has no snapshot folder. Open the normal app or the review launcher, then save again.")
            : await _recorder.SaveAsync(now);
        Add(alert);
        return alert;

        AlertEntry Failed(string detail) => new(StatusKind.Danger, "The snapshot could not be saved", detail, now.LocalDateTime);
    }

    /// <summary>Adds alerts to the list.</summary>
    /// <param name="alerts">The alerts. A missing one means that nothing went wrong.</param>
    private void Add(params AlertEntry?[] alerts)
    {
        if (alerts.OfType<AlertEntry>().Where(alert => !Alerts.Contains(alert)).Distinct().ToList() is { Count: > 0 } added)
        {
            foreach (var alert in added)
            {
                alert.PropertyChanged += (_, _) => OnPropertyChanged(nameof(NewAlerts));
            }

            Alerts = [.. added.Concat(Alerts).Take(KeptAlerts)];
            Noticed?.Invoke(this, added);
        }
    }

    /// <summary>Opens the page of a tab. The page about snapshots looks what is in the folder now.</summary>
    /// <param name="value">The number of the tab.</param>
    partial void OnPageIndexChanged(int value)
    {
        if (value < 0 || value >= _pages.Length)
        {
            PageIndex = Array.IndexOf(_pages, Page);
            return;
        }

        Page = _pages[value];
        if (Page == Snapshots)
        {
            _ = Snapshots.RefreshAsync();
        }
    }

    /// <summary>Opens the settings.</summary>
    [RelayCommand]
    private void ShowSettings() => PageIndex = Array.IndexOf(_pages, SettingsPages);
}
