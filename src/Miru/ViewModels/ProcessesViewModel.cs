using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>The running processes and the details of one.</summary>
public sealed partial class ProcessesViewModel : ObservableObject
{
    /// <summary>Reads some types with administrator rights.</summary>
    private readonly Func<SnapshotTypes, Task> _readAsAdministrator;

    /// <summary>Every running process.</summary>
    private Dictionary<(uint? Id, DateTime? Started), ProcessRow> _rows = [];

    /// <summary>The latest reading, or null before the first.</summary>
    private SnapshotResult<ProcessSnapshot[]>? _last;

    /// <summary>Creates the page.</summary>
    /// <param name="settings">The settings.</param>
    /// <param name="readAsAdministrator">Reads some types with administrator rights.</param>
    public ProcessesViewModel(AppSettings settings, Func<SnapshotTypes, Task> readAsAdministrator)
    {
        ArgumentNullException.ThrowIfNull(settings);
        (Settings, _readAsAdministrator) = (settings, readAsAdministrator);
        settings.HideCommandLines.PropertyChanged += (_, _) => ShowDetails();
        settings.ShowSystemValues.PropertyChanged += (_, _) => ShowDetails();
    }

    /// <summary>The settings.</summary>
    public AppSettings Settings { get; }

    /// <summary>What the user typed.</summary>
    [ObservableProperty]
    public partial string Query { get; set; } = string.Empty;

    /// <summary>The processes that the search found.</summary>
    public LiveList<ProcessRow> Visible { get; } = [];

    /// <summary>The highlighted process, or null when it is not in the list.</summary>
    [ObservableProperty]
    public partial ProcessRow? Selected { get; set; }

    /// <summary>The process whose details are shown. They stay when a search leaves it out, and when it ends.</summary>
    [ObservableProperty]
    public partial ProcessRow? Current { get; private set; }

    /// <summary>The values that every system has.</summary>
    public LiveList<ValueRow> Shared { get; } = [];

    /// <summary>The values that only some systems have.</summary>
    public LiveList<ValueRow> SystemOnly { get; } = [];

    /// <summary>Whether there are values that only some systems have.</summary>
    public bool HasSystemOnly => SystemOnly.Count > 0;

    /// <summary>How many processes are in the list.</summary>
    public string? Shown => !IsOn || _last is not { Success: true } ? null
        : !string.IsNullOrWhiteSpace(Query) ? $"{Visible.Count} of {_rows.Count} shown"
        : _last.IsPartial ? $"{_rows.Count} reported (partial)"
        : $"{_rows.Count} running";

    /// <summary>Whether the visible list contains CPU readings without two comparable counter samples.</summary>
    public bool HasUnmeasuredLoad => Visible.Any(row => row.Load is null);

    /// <summary>Whether the list is empty.</summary>
    public bool IsEmpty => Visible.Count == 0;

    /// <summary>Why the list is empty.</summary>
    public string EmptyTitle => !IsOn ? "Processes are turned off" : _last is null ? "Reading…" : _last.Success ? (_rows.Count == 0 ? "No processes reported" : "Nothing found") : "The reading failed";

    /// <summary>What helps when the list is empty.</summary>
    public string EmptyMessage => !IsOn ? "Turn them on in Settings, under What is read."
        : _last is null ? "The first reading is on its way."
        : _last.Success ? (_rows.Count == 0 ? "The latest reading did not report any running processes." : "Clear the search to see every process.")
        : $"The system answered “{_last.Error.Trim()}”.";

    /// <summary>Whether the process with the details no longer runs.</summary>
    public bool HasEnded => Current is not null && !_rows.ContainsKey(ProcessRow.Key(Current.Process));

    /// <summary>Why the inspector still shows an item that is not in the table.</summary>
    public string? SelectionNote => Current is null || Selected is not null ? null
        : HasEnded ? (_last?.IsPartial == true ? "Not reported in this partial reading" : "Ended since the last reading")
        : "Outside the current filter";

    /// <summary>The program file, or why it is not shown.</summary>
    public string Path => Current is null ? string.Empty : Current.Path ?? "Path not reported";

    /// <summary>The command line, or null if it is hidden.</summary>
    public string? CommandLine => Settings.HideCommandLines.IsOn ? null : Current?.CommandLine;

    /// <summary>Whether the page offers administrator rights.</summary>
    public bool OffersAdministrator => Current is { Path: null } && !HasEnded && Settings.OfferAdministrator.IsOn;

    /// <summary>Whether processes are read at all.</summary>
    private bool IsOn => Settings.Types.HasFlag(SnapshotTypes.Processes);

    /// <summary>Shows a new reading. The search and the highlight stay.</summary>
    /// <param name="result">The latest reading, or null if there is none.</param>
    public void Show(SnapshotResult<ProcessSnapshot[]>? result)
    {
        if (result is null || result != _last)
        {
            var elapsed = result?.CollectedAtUtc - _last?.CollectedAtUtc ?? TimeSpan.Zero;
            _last = result;
            _rows = (result?.Data ?? []).Where(ProcessRow.IsProcess).DistinctBy(ProcessRow.Key).ToDictionary(ProcessRow.Key, process =>
            {
                if (!_rows.TryGetValue(ProcessRow.Key(process), out var row))
                {
                    return new ProcessRow(process);
                }

                row.Show(process, elapsed);
                return row;
            });
            ShowList();
            if (_rows.Count == 0)
            {
                Current = null;
            }

            Selected ??= Current is null ? Visible.MaxBy(row => row.Process.WorkingSetSize ?? 0) : null;
            ShowDetails();
        }
    }

    /// <summary>Searches.</summary>
    /// <param name="value">What the user typed.</param>
    partial void OnQueryChanged(string value) => ShowList();

    /// <summary>Opens the highlighted process.</summary>
    /// <param name="value">The process.</param>
    partial void OnSelectedChanged(ProcessRow? value)
    {
        Current = value ?? Current;
        OnPropertyChanged(nameof(SelectionNote));
    }

    /// <summary>Shows the details of another process.</summary>
    /// <param name="value">The process.</param>
    partial void OnCurrentChanged(ProcessRow? value) => ShowDetails();

    /// <summary>Reads the processes with administrator rights.</summary>
    /// <returns>A task that ends when they are shown.</returns>
    [RelayCommand]
    private Task ReadAsAdministratorAsync() => _readAsAdministrator(SnapshotTypes.Processes);

    /// <summary>Shows the list again and keeps the highlight.</summary>
    private void ShowList()
    {
        Visible.Show(Find());
        Selected = Current is not null && Visible.Contains(Current) ? Current : null;
        OnPropertyChanged(nameof(HasUnmeasuredLoad));
        OnPropertyChanged(nameof(Shown));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmptyTitle));
        OnPropertyChanged(nameof(EmptyMessage));
    }

    /// <summary>Shows the details again.</summary>
    private void ShowDetails()
    {
        var process = Current?.Process;
        Shared.Show(Rows(
            ("Name", process?.Name),
            ("ID", $"{process?.ProcessId}"),
            ("Parent", _rows.Values.FirstOrDefault(row => row.Process.ProcessId == process?.ParentProcessId)?.Process.Name ?? $"{process?.ParentProcessId}"),
            ("Processor", Display.Percent(Current?.Load)),
            ("Memory", Display.Bytes(process?.WorkingSetSize)),
            ("Threads", Display.Count(process?.ThreadCount)),
            ("Handles", Display.Count(process?.HandleCount)),
            ("Priority", $"{process?.Priority}"),
            ("Started", Display.DayAndTime(process?.CreationDate))));
        SystemOnly.Show(!Settings.ShowSystemValues.IsOn ? [] : Rows(
            ("Data read", Display.Bytes(process?.ReadTransferCount)),
            ("Data written", Display.Bytes(process?.WriteTransferCount))));
        OnPropertyChanged(nameof(HasSystemOnly));
        OnPropertyChanged(nameof(HasEnded));
        OnPropertyChanged(nameof(SelectionNote));
        OnPropertyChanged(nameof(Path));
        OnPropertyChanged(nameof(CommandLine));
        OnPropertyChanged(nameof(OffersAdministrator));

        static IEnumerable<ValueRow> Rows(params (string Name, string? Value)[] values) =>
            values.Where(value => !string.IsNullOrEmpty(value.Value)).Select(value => new ValueRow(value.Name, value.Value!));
    }

    /// <summary>Finds processes. The table sorts them.</summary>
    /// <returns>The processes.</returns>
    private IEnumerable<ProcessRow> Find()
    {
        var query = Query.Trim();
        return _rows.Values.Where(row =>
            row.Process.Name?.Contains(query, StringComparison.CurrentCultureIgnoreCase) == true || $"{row.Process.ProcessId}".Contains(query, StringComparison.Ordinal));
    }
}
