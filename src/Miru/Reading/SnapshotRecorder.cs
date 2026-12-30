using System.Text.Json;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Reading;

/// <summary>Saves a snapshot when the settings ask for one, and deletes those that are too old.</summary>
/// <param name="settings">The settings.</param>
/// <param name="folder">Where the snapshots are.</param>
/// <param name="read">Reads everything that is turned on.</param>
public sealed class SnapshotRecorder(AppSettings settings, SnapshotFolder folder, Func<Task<MachineSnapshot>> read)
{
    /// <summary>How long to wait after a failure.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromHours(1);

    /// <summary>When the last attempt failed, or null if it did not.</summary>
    private DateTimeOffset? _failedAt;

    /// <summary>The last attempt.</summary>
    private Task<AlertEntry?>? _saving;

    /// <summary>Saves a snapshot if it is time for one.</summary>
    /// <param name="now">The moment.</param>
    /// <returns>An alert if that did not work and the user does not know yet, or null.</returns>
    public async Task<AlertEntry?> SaveIfDueAsync(DateTimeOffset now)
    {
        if (_saving is { IsCompleted: false } || settings.Types == SnapshotTypes.None || Between(_failedAt, now) < Patience
            || SnapshotChoices.Schedules[settings.SaveSnapshots.Selected] is not { } interval)
        {
            return null;
        }

        var isKnown = _failedAt is not null;
        var alert = await (_saving = SaveAsync(now, interval));
        return isKnown ? null : alert;
    }

    /// <summary>Saves a snapshot now, or waits for the one that is on its way.</summary>
    /// <param name="now">The moment.</param>
    /// <returns>An alert if that did not work, or null.</returns>
    public Task<AlertEntry?> SaveAsync(DateTimeOffset now) => _saving is { IsCompleted: false } saving ? saving : _saving = SaveAsync(now, TimeSpan.Zero);

    /// <summary>Measures the time between two moments. The clock can be set back, so a moment in the future counts too.</summary>
    /// <param name="moment">The one moment, or null if there is none.</param>
    /// <param name="now">The other moment.</param>
    /// <returns>The time, or null if there is none.</returns>
    private static TimeSpan? Between(DateTimeOffset? moment, DateTimeOffset now) => (now - moment)?.Duration();

    /// <summary>Saves a snapshot, and deletes those that are too old.</summary>
    /// <param name="now">The moment.</param>
    /// <param name="interval">The time since the newest snapshot. If less has passed, there is nothing to do.</param>
    /// <returns>An alert if that did not work, or null.</returns>
    private async Task<AlertEntry?> SaveAsync(DateTimeOffset now, TimeSpan interval)
    {
        if (settings.Types == SnapshotTypes.None)
        {
            return Failed("Every type is turned off in Settings, under What is read.");
        }

        try
        {
            if (interval > TimeSpan.Zero && Between(folder.Last, now) < interval)
            {
                return null;
            }

            MachineSnapshot snapshot;
            try
            {
                snapshot = await read();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or OperationCanceledException or NotSupportedException or JsonException)
            {
                return Failed("The collector could not finish this reading. Check What is read in Settings, then try again.");
            }

            if (snapshot.Processes is not { Success: true } && !HardwareCatalog.Types.Any(type => type.Read(snapshot) is { WasRead: true }))
            {
                return Failed("Miru could not read any of the enabled types. Check What is read in Settings and try again.");
            }

            var notice = await Task.Run(() => Write(snapshot));
            _failedAt = notice?.Kind == StatusKind.Danger ? now : null;
            return notice;
        }
        catch (Exception error) when (IsFolderProblem(error))
        {
            return Failed(error switch
            {
                UnauthorizedAccessException => "Access to the snapshot folder was denied. Choose a writable folder in Settings under Snapshots.",
                ArgumentException or NotSupportedException or PathTooLongException => "The snapshot folder path is invalid. Choose another folder in Settings under Snapshots.",
                _ when File.Exists(settings.SnapshotPath.Path) => "The snapshot folder points to a file. Choose a folder in Settings under Snapshots.",
                DirectoryNotFoundException => "The snapshot folder or its drive is unavailable. Reconnect it or choose another folder in Settings under Snapshots.",
                IOException io when (io.HResult & 0xffff) is 39 or 112 && OperatingSystem.IsWindows() => "The snapshot drive is full. Free some space or choose another folder in Settings under Snapshots.",
                _ => "The snapshot folder could not be written. Check free space and folder access, or choose another folder in Settings under Snapshots.",
            });
        }

        AlertEntry Failed(string detail)
        {
            _failedAt = now;
            return new(StatusKind.Danger, "The snapshot could not be saved", detail, now.LocalDateTime);
        }

        AlertEntry? Write(MachineSnapshot snapshot)
        {
            string text;
            try
            {
                text = SnapshotJson.Write(snapshot, settings);
            }
            catch (Exception error) when (error is JsonException or NotSupportedException or ArgumentException or InvalidOperationException)
            {
                return new(StatusKind.Danger, "The snapshot could not be saved", "A reading could not be encoded as snapshot JSON. Try taking a new reading.", now.LocalDateTime);
            }

            folder.Save(text, now);
            try
            {
                if (SnapshotChoices.Lifetimes[settings.KeepSnapshots.Selected] is { } lifetime)
                {
                    folder.DeleteBefore(now - lifetime);
                }
            }
            catch (Exception error) when (IsFolderProblem(error))
            {
                return new(StatusKind.Warn, "Snapshot saved", "An older snapshot could not be removed. Check folder access in Settings under Snapshots.", now.LocalDateTime);
            }

            return null;
        }

        static bool IsFolderProblem(Exception error) => error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException;
    }
}
