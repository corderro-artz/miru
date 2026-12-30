using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vaporsoft.Miru.Reading;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.ViewModels.Settings;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks that a save needs a reading and that a pause stops manual saves.</summary>
public sealed class PausedSnapshotTests : IDisposable
{
    /// <summary>The folder for this test only.</summary>
    private readonly string _folder = Directory.CreateTempSubdirectory("miru-").FullName;

    /// <summary>What the next reading returns.</summary>
    private MachineSnapshot _snapshot = SampleComputer.Snapshot;

    /// <summary>How often Miru asked for a reading.</summary>
    private int _reads;

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>The page tells the user how to resume reading before saving.</summary>
    [AvaloniaFact]
    public void SaveIsDisabledWithInstructionsUntilReadingContinues()
    {
        var main = Create();
        main.PageIndex = 3;
        var window = new MainWindow { DataContext = main };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var page = window.GetVisualDescendants().OfType<SnapshotsView>().Single();
            var button = page.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Save a snapshot now"));
            Assert.True(button.IsEnabled);

            main.Live.IsPaused = true;
            Dispatcher.UIThread.RunJobs();
            Assert.False(button.IsEnabled);
            Assert.Contains(page.GetVisualDescendants().OfType<TextBlock>(),
                text => text.IsEffectivelyVisible && text.Text == "Choose Continue reading in the tray to save a snapshot.");

            main.Live.IsPaused = false;
            Dispatcher.UIThread.RunJobs();
            Assert.True(button.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>A read-only session must not fail a save silently with an empty bell.</summary>
    /// <returns>The check.</returns>
    [AvaloniaFact]
    public async Task NoRecorderExplainsManualFailure()
    {
        var main = SampleApplication.Create();
        Assert.False(await main.Snapshots.SaveAsync());
        var alert = Assert.Single(main.Alerts);
        Assert.Contains("session", alert.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.Same(alert, main.Snapshots.SaveNotice);
    }

    /// <summary>Review sessions only write on explicit request, persist across launches and select the first real pair.</summary>
    /// <returns>The check.</returns>
    [AvaloniaFact]
    public async Task ReviewWritesOnlyOnRequestAndReopensSameFolder()
    {
        var folder = Path.Combine(_folder, "review snapshots");
        var args = new[] { "--temporary-profile", "--review-snapshots", folder };
        var main = App.CreateReview(args, CreateCollector);
        main.Settings.SaveSnapshots.Selected = "Every hour";
        await main.SaveSnapshotAsync(DateTimeOffset.Now);
        Assert.False(Directory.Exists(folder));
        Assert.True(await main.Snapshots.SaveAsync());
        Assert.Single(main.Snapshots.Saved);
        Assert.True(SnapshotFolder.Read(main.Snapshots.Saved[0]).Processors?.Success);
        Assert.True(await main.Snapshots.SaveAsync());
        Assert.True(main.Snapshots.CanCompare);
        var pair = (main.Snapshots.Before, main.Snapshots.After);
        Assert.NotEqual(pair.Before, pair.After);
        Assert.True(await main.Snapshots.SaveAsync());
        Assert.Equal(pair, (main.Snapshots.Before, main.Snapshots.After));
        var reopened = App.CreateReview(args, CreateCollector);
        await reopened.Snapshots.RefreshAsync();
        Assert.Equal(3, reopened.Snapshots.Saved.Count);
        Assert.True(reopened.Snapshots.CanCompare);
        var verify = App.CreateReview([.. args, "--verify-startup"], CreateCollector);
        Assert.False(await verify.Snapshots.SaveAsync());
        Assert.Empty(verify.Snapshots.Saved);
        Assert.Equal(3, Directory.GetFiles(folder).Length);
    }

    /// <summary>Failures describe the actual stage without disclosing the path, and recovery preserves alert history.</summary>
    /// <returns>The check.</returns>
    [AvaloniaFact]
    public async Task BlockedFolderAndInvalidReadingHaveMatchingSafeReasons()
    {
        var main = Create();
        main.Settings.SnapshotPath.Path = Path.Combine(_folder, "first");
        Assert.True(await main.Snapshots.SaveAsync());
        Assert.True(await main.Snapshots.SaveAsync());
        Assert.True(main.Snapshots.SaveConfirmed);
        var block = Path.Combine(_folder, "sensitive-file");
        File.WriteAllText(block, "fixture");
        main.Settings.SnapshotPath.Path = block;
        Assert.False(await main.Snapshots.SaveAsync());
        Assert.False(main.Snapshots.SaveConfirmed);
        var blocked = Assert.Single(main.Alerts);
        Assert.Same(blocked, main.Snapshots.SaveNotice);
        Assert.Contains("points to a file", blocked.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(block, blocked.Detail, StringComparison.Ordinal);
        main.Settings.SnapshotPath.Path = _folder;
        _snapshot = new() { DesktopMonitors = SampleComputer.Ok("fixture", new[] { new DesktopMonitorSnapshot { RefreshRateHz = double.NaN } }) };
        Assert.False(await main.Snapshots.SaveAsync());
        Assert.Contains("encoded", main.Snapshots.SaveNotice!.Detail, StringComparison.Ordinal);
        Assert.Same(main.Alerts[0], main.Snapshots.SaveNotice);
        Assert.Empty(main.Snapshots.Saved);
        _snapshot = SampleComputer.Snapshot;
        Assert.True(await main.Snapshots.SaveAsync());
        Assert.Null(main.Snapshots.SaveNotice);
        Assert.True(main.Snapshots.SaveConfirmed);
        Assert.Equal(2, main.Alerts.Count);
        Assert.True(SnapshotFolder.Read(Assert.Single(main.Snapshots.Saved)).Processors?.Success);
    }

    /// <summary>An inaccessible destination reports denial without leaking its exception details.</summary>
    /// <returns>The check.</returns>
    [AvaloniaFact]
    public async Task DeniedFolderDoesNotLeakPath()
    {
        var recorder = new SnapshotRecorder(new AppSettings(), new(() => throw new UnauthorizedAccessException("private detail")), () => Task.FromResult(_snapshot));
        var result = await recorder.SaveAsync(DateTimeOffset.Now);
        Assert.NotNull(result);
        Assert.Contains("denied", result.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain("private detail", result.Detail, StringComparison.Ordinal);
    }

    /// <summary>A direct request while paused neither reads nor writes.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task ManualSaveSkipsTheCollectorWhilePausedAndWorksAfterResuming()
    {
        var main = Create();
        main.Live.IsPaused = true;
        Assert.False(await main.Snapshots.SaveAsync());
        Assert.Equal(0, _reads);
        Assert.Empty(Directory.GetFiles(_folder));
        Assert.Contains("Continue reading", Assert.Single(main.Alerts).Detail, StringComparison.Ordinal);

        main.Live.IsPaused = false;
        Assert.True(await main.Snapshots.SaveAsync());
        Assert.Equal(1, _reads);
        Assert.True(SnapshotFolder.Read(Assert.Single(main.Snapshots.Saved)).Processors?.Success);
    }

    /// <summary>Neither a manual save at the same instant nor a later scheduled save writes metadata alone.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task EmptyReadCannotReplaceAnExistingFileOrAddAComparisonCandidate()
    {
        var now = DateTimeOffset.UtcNow;
        var folder = new SnapshotFolder(() => _folder);
        var recorder = new SnapshotRecorder(new AppSettings(), folder, () =>
        {
            _reads++;
            return Task.FromResult(_snapshot);
        });
        Assert.Null(await recorder.SaveAsync(now));
        var saved = Assert.Single(folder.Files());
        var original = File.ReadAllText(saved.Path);

        _snapshot = new() { MachineName = "Computer", CollectedAtUtc = now };
        Assert.NotNull(await recorder.SaveAsync(now));
        await recorder.SaveIfDueAsync(now.AddDays(1));
        Assert.Equal(3, _reads);
        Assert.Equal(saved, Assert.Single(folder.Files()));
        Assert.Equal(original, File.ReadAllText(saved.Path));
    }

    /// <summary>Repeated saves stay distinct, including when both happen in the same second.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task RepeatedSavesKeepBothFilesAndChooseTheNewestPair()
    {
        var now = new DateTimeOffset(2026, 12, 24, 12, 15, 30, TimeSpan.Zero);
        var folder = new SnapshotFolder(() => _folder);
        var main = Create();
        await main.SaveSnapshotAsync(now);
        var original = Assert.Single(folder.Files());
        var text = File.ReadAllText(original.Path);
        folder.Save(text, now.AddMilliseconds(10));
        await main.Snapshots.RefreshAsync();
        Assert.Equal(text, File.ReadAllText(original.Path));
        Assert.Equal(original, main.Snapshots.Before);
        Assert.Equal("2026-12-24 12:15:30", main.Snapshots.Before!.Name);
        Assert.Equal("2026-12-24 12:15:30 (2)", main.Snapshots.After!.Name);
        Assert.True(main.Snapshots.CanCompare);

        folder.Save("{}", now.AddSeconds(1));
        folder.Save("{}", now.AddYears(1));
        Assert.Equal(4, folder.Files().Select(file => file.Name).Distinct().Count());
        folder.DeleteBefore(now.AddSeconds(1));
        Assert.Equal(2, folder.Files().Count());
    }

    /// <summary>A failed result alone is insufficient. A process reading alone is enough.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task ManualSaveNeedsASuccessfulResultAndAcceptsProcessesAlone()
    {
        var main = Create();
        _snapshot = new() { Bios = SnapshotResult<BiosSnapshot>.Fail("BIOS", "Failed", 1) };
        Assert.False(await main.Snapshots.SaveAsync());
        Assert.Empty(main.Snapshots.Saved);
        Assert.Single(main.Alerts);

        _snapshot = new() { Processes = SampleComputer.Snapshot.Processes };
        Assert.True(await main.Snapshots.SaveAsync());
        Assert.True(SnapshotFolder.Read(Assert.Single(main.Snapshots.Saved)).Processes?.Success);
    }

    /// <summary>Creates the application with a collector that answers each request once.</summary>
    /// <returns>The application.</returns>
    private MainViewModel Create() => new(CreateCollector, snapshots: _folder);

    /// <summary>Supplies the current synthetic snapshot without reading the host.</summary>
    /// <param name="options">Collection choices.</param>
    /// <returns>The collector.</returns>
    private FakeCollector CreateCollector(MachineSnapshotOptions options)
    {
        _reads++;
        var collector = new FakeCollector(options);
        collector.Send(_snapshot);
        return collector;
    }
}
