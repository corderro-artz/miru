using CommunityToolkit.Mvvm.ComponentModel;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Reading;

/// <summary>
/// Reads the computer in the background, as the settings ask. Every category has its own interval, and so does the load.
/// The library reads on other threads, and the results arrive on the thread that started the reader.
/// </summary>
public sealed partial class MachineReader : ObservableObject
{
    /// <summary>The settings.</summary>
    private readonly AppSettings _settings;

    /// <summary>Creates a collector.</summary>
    private readonly Func<MachineSnapshotOptions, IMachineSnapshotCollector> _create;

    /// <summary>Shows what was read.</summary>
    private readonly Action<MachineSnapshot> _show;

    /// <summary>What is being read now, by the setting that asks for it, with a way to stop it.</summary>
    private readonly Dictionary<Setting, (Plan Plan, CancellationTokenSource Stop)> _running = [];

    /// <summary>Whether the reader has started.</summary>
    private bool _isStarted;

    /// <summary>Creates the reader. It does nothing before <see cref="Start"/>.</summary>
    /// <param name="settings">The settings.</param>
    /// <param name="create">Creates a collector.</param>
    /// <param name="show">Shows what was read.</param>
    public MachineReader(AppSettings settings, Func<MachineSnapshotOptions, IMachineSnapshotCollector> create, Action<MachineSnapshot> show)
    {
        ArgumentNullException.ThrowIfNull(settings);
        (_settings, _create, _show) = (settings, create, show);
        foreach (var setting in settings.Readings.Concat<Setting>(
            [settings.LoadInterval, settings.HideCommandLines, settings.HideVariables, settings.SlowOnBattery, settings.BatteryInterval]))
        {
            setting.PropertyChanged += (_, _) => Update();
        }

        Update();
    }

    /// <summary>Whether the user paused reading.</summary>
    public bool IsPaused
    {
        get;
        set
        {
            field = value;
            Update();
        }
    }

    /// <summary>Whether the main window is open. Without it nobody sees the processes, so they are not read.</summary>
    public bool IsWindowOpen
    {
        get;
        set
        {
            field = value;
            Update();
        }
    } = true;

    /// <summary>Whether the computer runs on its battery.</summary>
    public bool IsOnBattery
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Update();
            }
        }
    }

    /// <summary>The expected time between load samples under the current power policy.</summary>
    public TimeSpan LoadCadence => Intervals.Length(Pace(_settings.LoadInterval.Selected)) ?? TimeSpan.Zero;

    /// <summary>How often the load is read now, to go on with a sentence.</summary>
    [ObservableProperty]
    public partial string LoadPace { get; private set; } = string.Empty;

    /// <summary>Starts to read.</summary>
    public void Start()
    {
        _isStarted = true;
        Update();
    }

    /// <summary>Reads some types once with administrator rights. The system asks the user first.</summary>
    /// <param name="types">The types.</param>
    /// <returns>A task that ends when they are shown.</returns>
    public async Task ReadAsAdministratorAsync(SnapshotTypes types)
    {
        var collector = _create(new() { Types = types, IncludeProcessCommandLines = !_settings.HideCommandLines.IsOn, RequestElevation = true });
        await collector.TryRunHelperAsync();
        _show(await collector.CollectAsync());
    }

    /// <summary>Reads everything that is turned on, once.</summary>
    /// <returns>The snapshot.</returns>
    public Task<MachineSnapshot> ReadOnceAsync() => Collector(Create(_settings.Types, _settings.LoadInterval.Selected)).CollectAsync();

    /// <summary>Stops what the settings no longer ask for, and starts what is new. The rest goes on.</summary>
    private void Update()
    {
        var pace = Pace(_settings.LoadInterval.Selected);
        LoadPace = pace.ToLowerInvariant() + (pace == _settings.LoadInterval.Selected ? string.Empty : ", on battery");
        if (!_isStarted)
        {
            return;
        }

        foreach (var (setting, plan) in Plans())
        {
            if (_running.TryGetValue(setting, out var current))
            {
                if (current.Plan == plan)
                {
                    continue;
                }

                current.Stop.Cancel();
                _running.Remove(setting);
            }

            if (plan.Types != SnapshotTypes.None)
            {
                var stop = new CancellationTokenSource();
                _running[setting] = (plan, stop);
                Read(plan, stop.Token);
            }
        }
    }

    /// <summary>Works out what each setting asks for.</summary>
    /// <returns>The settings and their plans. A plan without types reads nothing.</returns>
    private IEnumerable<(Setting Setting, Plan Plan)> Plans()
    {
        yield return (_settings.LoadInterval, Create(LoadSample.Types, Pace(_settings.LoadInterval.Selected)));
        foreach (var reading in _settings.Readings)
        {
            var isSeen = IsWindowOpen || !reading.AllTypes.HasFlag(SnapshotTypes.Processes);
            yield return (reading, Create(isSeen ? reading.AllTypes & ~LoadSample.Types : SnapshotTypes.None, Pace(reading.Interval)));
        }
    }

    /// <summary>Makes a short interval longer on battery, if the user wants that.</summary>
    /// <param name="interval">The interval in words.</param>
    /// <returns>The interval to use now.</returns>
    private string Pace(string interval) =>
        IsOnBattery && _settings.SlowOnBattery.IsOn ? Intervals.Longer(interval, _settings.BatteryInterval.Selected) : interval;

    /// <summary>Works out what to read, without what is turned off or hidden.</summary>
    /// <param name="types">The types.</param>
    /// <param name="interval">The interval in words.</param>
    /// <returns>The plan.</returns>
    private Plan Create(SnapshotTypes types, string interval)
    {
        types &= IsPaused ? SnapshotTypes.None : _settings.Types;
        return new(
            types,
            Intervals.Length(interval),
            types.HasFlag(SnapshotTypes.EnvironmentVariables) && !_settings.HideVariables.IsOn,
            types.HasFlag(SnapshotTypes.Processes) && !_settings.HideCommandLines.IsOn);
    }

    /// <summary>Creates the collector for a plan.</summary>
    /// <param name="plan">What to read.</param>
    /// <returns>The collector.</returns>
    private IMachineSnapshotCollector Collector(Plan plan) =>
        _create(new() { Types = plan.Types, IncludeEnvironmentValues = plan.WithVariables, IncludeProcessCommandLines = plan.WithCommandLines });

    /// <summary>Reads until it is stopped. An error that the library does not expect ends Miru, so that it is not missed.</summary>
    /// <param name="plan">What to read.</param>
    /// <param name="stop">Stops it.</param>
    private async void Read(Plan plan, CancellationToken stop)
    {
        var collector = Collector(plan);
        try
        {
            if (plan.Interval is not { } interval)
            {
                Show(await collector.CollectAsync(stop));
                return;
            }

            await foreach (var snapshot in collector.PollAsync(interval, stop))
            {
                Show(snapshot);
            }
        }
        catch (OperationCanceledException)
        {
            // The settings changed, or the user paused.
        }

        void Show(MachineSnapshot snapshot)
        {
            stop.ThrowIfCancellationRequested();
            _show(snapshot);
        }
    }

    /// <summary>What to read, and how often.</summary>
    /// <param name="Types">The types.</param>
    /// <param name="Interval">The interval, or null to read once.</param>
    /// <param name="WithVariables">Whether to read the values of environment variables.</param>
    /// <param name="WithCommandLines">Whether to read command lines.</param>
    private sealed record Plan(SnapshotTypes Types, TimeSpan? Interval, bool WithVariables, bool WithCommandLines);
}
