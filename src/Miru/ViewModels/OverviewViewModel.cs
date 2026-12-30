using CommunityToolkit.Mvvm.ComponentModel;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>The front page: device inventory, live load and volume usage.</summary>
public sealed partial class OverviewViewModel : ObservableObject
{
    /// <summary>The settings.</summary>
    private readonly AppSettings _settings;

    /// <summary>The pages with hardware.</summary>
    private readonly IReadOnlyList<HardwarePage> _pages;

    /// <summary>The numbers at the top.</summary>
    private readonly StatTile _processor = new("Processor", "cpu"), _memory = new("Memory", "ram"), _pageFile = new("Page file", "layers"),
        _processes = new("Processes", "apps"), _running = new("Running for", "clock");

    /// <summary>What was last shown.</summary>
    private MachineSnapshot _last = new();

    /// <summary>Creates the page.</summary>
    /// <param name="live">The load.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="pages">The pages with hardware.</param>
    public OverviewViewModel(LiveReadings live, AppSettings settings, IReadOnlyList<HardwarePage> pages)
    {
        ArgumentNullException.ThrowIfNull(settings);
        (Live, _settings, _pages) = (live, settings, pages);
        string[] featured = ["cpu", "ram", "gpu", "mon", "disk", "net", "board"];
        Components = [.. featured.Select(id => pages.Single(page => page.Kind.Id == id))];
        DevicePages.Show(Components);
        Stats = [_processor, _memory, _pageFile, _processes, _running];
        settings.VolumeLimit.PropertyChanged += (_, _) => ShowVolumes();
        Show(_last);
    }

    /// <summary>The load.</summary>
    public LiveReadings Live { get; }

    /// <summary>The numbers at the top.</summary>
    public IReadOnlyList<StatTile> Stats { get; }

    /// <summary>The main components.</summary>
    public IReadOnlyList<HardwarePage> Components { get; }

    /// <summary>The boot drive when identified by the partition inventory.</summary>
    [ObservableProperty]
    public partial string SystemDisk { get; private set; } = string.Empty;

    /// <summary>The device cards that fit on the current inventory page.</summary>
    public PageSlice<HardwarePage> DevicePages { get; } = new(page => page.Kind.Id);

    /// <summary>The volume meters that fit on the current page.</summary>
    public PageSlice<VolumeMeter> VolumePages { get; } = new(row => row.Volume.Name);

    /// <summary>The volumes.</summary>
    public LiveList<VolumeMeter> Volumes { get; } = [];

    /// <summary>Why there are no volumes, when there are none.</summary>
    [ObservableProperty]
    public partial string VolumeStatus { get; private set; } = string.Empty;

    /// <summary>The ordered pages below the overview statistics.</summary>
    public static IReadOnlyList<string> SectionNames { get; } = ["Device inventory", "Load", "Volumes"];

    /// <summary>The selected page below the overview statistics.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentSection))]
    public partial int SectionIndex { get; set; }

    /// <summary>The name of the selected section, also shown beside its page dots.</summary>
    public string CurrentSection => SectionNames[Math.Clamp(SectionIndex, 0, SectionNames.Count - 1)];

    /// <summary>Whether everything that is turned on was read.</summary>
    [ObservableProperty]
    public partial bool IsComplete { get; private set; }

    /// <summary>Shows a new reading.</summary>
    /// <param name="all">The latest result of each type.</param>
    public void Show(MachineSnapshot all)
    {
        ArgumentNullException.ThrowIfNull(all);
        _last = all;
        ShowStats();
        ShowVolumes();
        SystemDisk = ComponentCatalog.SystemDrive(all, Status);
        VolumeStatus = Status("vol");
        IsComplete = _settings.Types != SnapshotTypes.None
            && _pages.All(page => page.Kind.State is ReadState.Complete or ReadState.Empty or ReadState.Off)
            && (!_settings.Types.HasFlag(SnapshotTypes.Processes) || all.Processes is { Success: true, IsPartial: false });

        string Status(string id) => _pages.First(page => page.Kind.Id == id).Status;
    }

    /// <summary>Writes a time in its two largest units.</summary>
    /// <param name="time">The time.</param>
    /// <returns>Such as "3 days 4 hours".</returns>
    private static string Duration(TimeSpan time)
    {
        var (days, hours) = (Unit((int)time.TotalDays, "day"), Unit(time.Hours, "hour"));
        return time.TotalDays >= 1 ? $"{days} {hours}" : time.TotalHours >= 1 ? $"{hours} {time.Minutes} min" : $"{time.Minutes} min";

        static string Unit(int count, string name) => $"{count} {name}{(count == 1 ? string.Empty : "s")}";
    }

    /// <summary>Shows the numbers at the top.</summary>
    private void ShowStats()
    {
        var processors = _last.Processors?.Data;
        _processor.Show(
            Live.Processor is { } load ? $"{Display.Whole(load)} %" : null,
            Display.List(Display.Measure(processors is [var only] ? only.CurrentClockSpeed ?? only.MaxClockSpeed : null, "MHz"),
                Display.Measure(processors is { Length: > 0 } && processors.All(p => p.NumberOfLogicalProcessors is > 0) ? (ulong)processors.Sum(p => p.NumberOfLogicalProcessors!.Value) : null, "threads"))?.Replace(", ", "\n", StringComparison.Ordinal));

        var system = _last.OperatingSystem?.Data;
        _memory.Show(
            Live.Memory is { } memory ? $"{Display.Whole(memory)} %" : null,
            system is { TotalVisibleMemorySize: { } total, FreePhysicalMemory: { } free } ? $"{Display.Bytes(total - Math.Min(free, total))} of {Display.Bytes(total)}" : null);

        var pages = system?.SizeStoredInPagingFiles;
        _pageFile.Show(
            pages is > 0 && system!.FreeSpaceInPagingFiles is { } rest ? Display.Bytes(pages - Math.Min(rest, pages.Value)) : null,
            pages is null ? null : pages == 0 ? "None" : $"Of {Display.Bytes(pages)}");

        var processes = _last.Processes?.Data?.Where(ProcessRow.IsProcess).ToList();
        _processes.Show(
            Display.Count((ulong?)processes?.Count ?? system?.NumberOfProcesses),
            processes?.MaxBy(process => process.WorkingSetSize ?? 0)?.Name is { } largest ? $"Largest is {largest}" : null);

        var started = system?.LastBootUpTime;
        _running.Show(
            started is { } start ? Duration(_last.OperatingSystem!.CollectedAtUtc.LocalDateTime - start) : null,
            started is null ? null : $"Since {Display.DayAndTime(started)}");
    }

    /// <summary>Shows the volumes, also after their limit changed.</summary>
    private void ShowVolumes()
    {
        Volumes.Show(VolumeUse.Read(_last).Select(volume => new VolumeMeter(volume, _settings.VolumeLimit.IsOver(volume.Used))));
        VolumePages.Show(Volumes);
    }
}
