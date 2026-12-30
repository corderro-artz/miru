using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.Reading;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>The saved snapshots, and what changed between two of them.</summary>
public sealed partial class SnapshotsViewModel : ObservableObject
{
    /// <summary>The current visibility settings.</summary>
    private readonly AppSettings _settings;

    /// <summary>Where the snapshots are saved.</summary>
    private readonly SnapshotFolder? _folder;

    /// <summary>Saves a new snapshot.</summary>
    private readonly Func<Task<AlertEntry?>> _save;

    /// <summary>Only the newest comparison can update the screen.</summary>
    private int _comparison;

    /// <summary>Creates the comparison and follows changes to the visible values.</summary>
    /// <param name="settings">The settings, with what is hidden.</param>
    /// <param name="folder">Where the snapshots are, or null if there are none.</param>
    /// <param name="save">Saves a snapshot now, and tells whether that worked.</param>
    public SnapshotsViewModel(AppSettings settings, SnapshotFolder? folder, Func<Task<AlertEntry?>> save)
    {
        ArgumentNullException.ThrowIfNull(settings);
        (_settings, _folder, _save) = (settings, folder, save);
        foreach (var setting in new[] { settings.ShowSystemValues, settings.HideIdentifiers, settings.HideVariables })
        {
            setting.PropertyChanged += (_, _) => Choose();
        }
    }

    /// <summary>Whether the choice changes because the list does, and not because the user chose something.</summary>
    private bool _isListing;

    /// <summary>Distinguishes an unavailable library from a successful empty listing.</summary>
    private bool _folderUnavailable;

    /// <summary>The snapshots, newest first.</summary>
    public LiveList<SavedSnapshot> Saved { get; } = [];

    /// <summary>The first snapshot of the comparison.</summary>
    [ObservableProperty]
    public partial SavedSnapshot? Before { get; set; }

    /// <summary>The second snapshot of the comparison.</summary>
    [ObservableProperty]
    public partial SavedSnapshot? After { get; set; }

    /// <summary>The kinds of hardware that are different.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<HardwareChange> Changes { get; private set; } = [];

    /// <summary>The kinds that did not change, in a sentence.</summary>
    [ObservableProperty]
    public partial string? Same { get; private set; }

    /// <summary>The kinds that cannot be compared, in a sentence.</summary>
    [ObservableProperty]
    public partial string? Missing { get; private set; }

    /// <summary>The kinds skipped because a reading was partial.</summary>
    [ObservableProperty]
    public partial string? Incomplete { get; private set; }

    /// <summary>Whether there is a comparison.</summary>
    [ObservableProperty]
    public partial bool CanCompare { get; private set; }

    /// <summary>Coverage of the two readings, without treating absent or partial categories as unchanged.</summary>
    [ObservableProperty]
    public partial string? ComparisonSummary { get; private set; }

    /// <summary>Compact exclusions shown before the differences, with the full category list below.</summary>
    [ObservableProperty]
    public partial string? CoverageNote { get; private set; }

    /// <summary>The title when there is no comparison.</summary>
    [ObservableProperty]
    public partial string EmptyTitle { get; private set; } = string.Empty;

    /// <summary>Why there is no comparison.</summary>
    [ObservableProperty]
    public partial string EmptyMessage { get; private set; } = string.Empty;

    /// <summary>The latest manual-save problem stays visible until the next save succeeds.</summary>
    [ObservableProperty]
    public partial AlertEntry? SaveNotice { get; private set; }

    /// <summary>One current success receipt; a new attempt immediately replaces it.</summary>
    [ObservableProperty]
    public partial bool SaveConfirmed { get; private set; }

    /// <summary>Looks for the snapshots and compares two of them: those that the user chose, or else the newest.</summary>
    /// <returns>A task that ends when the comparison is shown.</returns>
    public async Task RefreshAsync()
    {
        try
        {
            var saved = await Task.Run(() => _folder?.Files(reportUnavailable: true).OrderByDescending(file => file.At).ThenByDescending(file => file.Sequence).ToList() ?? []);

            _folderUnavailable = false;

            // A list on the screen takes the choice away while it changes.
            _isListing = true;
            var (before, after) = (Before, After);
            Saved.Show(saved);
            if (before is not null && after is not null && saved.Contains(before) && saved.Contains(after))
            {
                (Before, After) = (before, after);
            }
            else
            {
                (After, Before) = (saved.FirstOrDefault(), saved.Skip(1).FirstOrDefault());
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            _isListing = true;
            _folderUnavailable = true;
            Saved.Show([]);
            (Before, After) = (null, null);
        }
        finally
        {
            _isListing = false;
        }

        await CompareAsync();
    }

    /// <summary>Saves a snapshot now.</summary>
    /// <returns>Whether that worked. If not, there is an alert.</returns>
    public async Task<bool> SaveAsync()
    {
        SaveConfirmed = false;
        SaveNotice = null;
        var notice = await _save();
        SaveNotice = notice;
        SaveConfirmed = notice is null;
        await RefreshAsync();
        return notice?.Kind != StatusKind.Danger;
    }

    /// <summary>Compares the two snapshots.</summary>
    /// <returns>A task that ends when the comparison is shown.</returns>
    private async Task CompareAsync()
    {
        var comparison = ++_comparison;
        if (_folderUnavailable)
        {
            Show([], "Snapshot folder unavailable", "Check access to the folder, or choose another folder in Settings under Snapshots.");
            return;
        }

        if (Before is not { } before || After is not { } after)
        {
            Show([], "Two snapshots are needed", Saved.Count == 1
                ? "One snapshot is saved. Save another reading to see what changed."
                : "Save a reading now and another later to compare hardware changes.");
            return;
        }

        if (string.Equals(before.Path, after.Path, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
        {
            Show([], "Choose two different snapshots", "Before and After point to the same saved file.");
            return;
        }

        try
        {
            var kinds = await Task.Run(() =>
            {
                var (first, second) = (SnapshotFolder.Read(before), SnapshotFolder.Read(after));
                return HardwareCatalog.Types.Select(type => (type.Name, HardwareChange.Find(type, first, second, _settings))).ToList();
            });
            if (comparison == _comparison)
            {
                Show(kinds);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            if (comparison == _comparison)
            {
                Show([], "A snapshot could not be read", exception is JsonException
                    ? "The file is invalid or uses an incompatible format. Choose another snapshot."
                    : "Check access to the file or choose another snapshot.");
            }
        }
    }

    /// <summary>Shows a comparison, or why there is none.</summary>
    /// <param name="kinds">The kinds of hardware, without a change for those that are not in both snapshots.</param>
    /// <param name="title">The title when there is no comparison.</param>
    /// <param name="message">Why there is no comparison.</param>
    private void Show(List<(string Name, HardwareChange? Change)> kinds, string title = "", string message = "")
    {
        (CanCompare, EmptyTitle, EmptyMessage) = (kinds.Count > 0, title, message);
        var complete = kinds.Count(kind => kind.Change is { Incomplete: false });
        Changes = [.. kinds.Select(kind => kind.Change).OfType<HardwareChange>().Where(change => change is { IsDifferent: true, Incomplete: false })];
        ComparisonSummary = kinds.Count == 0 ? null
            : complete == 0 ? "No complete categories to compare."
            : Changes.Count == 0 ? $"No changes in {complete} compared {(complete == 1 ? "category" : "categories")}."
            : $"{Changes.Count} of {complete} compared {(complete == 1 ? "category" : "categories")} changed.";
        Same = Names(kinds.Where(kind => kind.Change is { Incomplete: false, IsDifferent: false }));
        Incomplete = Names(kinds.Where(kind => kind.Change is { Incomplete: true }));
        Missing = Names(kinds.Where(kind => kind.Change is null));
        var partial = kinds.Count(kind => kind.Change is { Incomplete: true });
        var unavailable = kinds.Count(kind => kind.Change is null);
        var excluded = new List<string>();
        if (partial > 0)
        {
            excluded.Add($"{partial} partial");
        }

        if (unavailable > 0)
        {
            excluded.Add($"{unavailable} unavailable");
        }

        CoverageNote = excluded.Count == 0 ? null
            : $"Skipped {string.Join(" and ", excluded)} {(partial + unavailable == 1 ? "category" : "categories")}. See comparison coverage below.";

        static string? Names(IEnumerable<(string Name, HardwareChange? Change)> kinds) =>
            string.Join(", ", kinds.Select(kind => kind.Name)) is { Length: > 0 } names ? names : null;
    }

    /// <summary>Compares again when the user chooses another first snapshot.</summary>
    /// <param name="value">The snapshot.</param>
    partial void OnBeforeChanged(SavedSnapshot? value) => Choose();

    /// <summary>Compares again when the user chooses another second snapshot.</summary>
    /// <param name="value">The snapshot.</param>
    partial void OnAfterChanged(SavedSnapshot? value) => Choose();

    /// <summary>Compares again, unless the list is changing.</summary>
    private void Choose()
    {
        if (!_isListing)
        {
            // Remove previously visible private values before reading the files again.
            Changes = [];
            ComparisonSummary = null;
            Same = Missing = Incomplete = null;
            _ = CompareAsync();
        }
    }
}
