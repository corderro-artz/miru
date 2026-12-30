using Avalonia.Headless.XUnit;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.Reading;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks that unavailable or identical input cannot masquerade as a useful result.</summary>
public sealed class SecondaryPolishTests
{
    /// <summary>Missing load is not zero; partial counts and a filtered list describe only what is known.</summary>
    [Fact]
    public void RunningCountAndWarmupReflectTheInput()
    {
        var main = SampleApplication.Create();
        var page = main.Processes;
        Assert.Null(page.Shown);
        main.Show(SampleComputer.Snapshot);
        Assert.Equal("5 running", page.Shown);
        Assert.True(page.HasUnmeasuredLoad);
        Assert.All(page.Visible, row => Assert.Equal("\u2014", row.LoadText));
        main.Show(SampleComputer.Later);
        Assert.Contains(page.Visible, row => row.Load == 0 && row.LoadText == "0%");
        page.Query = "no matches here";
        Assert.StartsWith("0 of ", page.Shown, StringComparison.Ordinal);
        Assert.False(page.HasUnmeasuredLoad);
        page.Query = string.Empty;
        main.Show(new() { Processes = SnapshotResult<ProcessSnapshot[]>.Ok([SampleComputer.Snapshot.Processes!.Data!.First(ProcessRow.IsProcess)], "fixture", 0, ["Partial"]) });
        Assert.Equal("1 reported (partial)", page.Shown);
    }

    /// <summary>A single file is not a comparison. Distinct saves in the same UTC second still compare.</summary>
    /// <returns>The check.</returns>
    [AvaloniaFact]
    public async Task SameFileIsNotComparableButSequencedSavesAre()
    {
        var dir = Directory.CreateTempSubdirectory("miru-secondary-");
        try
        {
            var files = new SnapshotFolder(() => dir.FullName);
            var settings = new AppSettings(dir.FullName);
            var page = new SnapshotsViewModel(settings, files, () => Task.FromResult<AlertEntry?>(null));
            var sample = SnapshotJson.Write(SampleComputer.Snapshot, settings);
            files.Save(sample, DateTimeOffset.UnixEpoch);
            await page.RefreshAsync();
            page.Before = page.After;
            Assert.False(page.CanCompare);
            Assert.Equal("Choose two different snapshots", page.EmptyTitle);
            Assert.Empty(page.Changes);

            files.Save(sample, DateTimeOffset.UnixEpoch);
            page.Before = page.After = null;
            await page.RefreshAsync();
            Assert.NotEqual(page.Before!.Path, page.After!.Path);
            Assert.Equal(page.Before.At, page.After.At);
            Assert.True(page.CanCompare);
            Assert.StartsWith("No changes in ", page.ComparisonSummary, StringComparison.Ordinal);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    /// <summary>A not-yet-created directory is empty; an existing regular file is not a library.</summary>
    [Fact]
    public void ARegularFileIsNotAnEmptyFolder()
    {
        var dir = Directory.CreateTempSubdirectory("miru-not-folder-");
        try
        {
            var path = Path.Combine(dir.FullName, "not-a-directory");
            var folder = new SnapshotFolder(() => path);
            Assert.Empty(folder.Files(reportUnavailable: true));
            File.WriteAllText(path, "fixture");
            Assert.ThrowsAny<IOException>(() => folder.Files(reportUnavailable: true).ToList());
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    /// <summary>Listing failure clears stale contents without misreporting an empty collection or disclosing paths.</summary>
    /// <returns>The check.</returns>
    [AvaloniaFact]
    public async Task LibraryListingFailureIsNotAnEmptyLibrary()
    {
        var dir = Directory.CreateTempSubdirectory("miru-directory-");
        try
        {
            var denied = false;
            var settings = new AppSettings(dir.FullName);
            var folder = new SnapshotFolder(() => denied ? throw new UnauthorizedAccessException("private path") : dir.FullName);
            var page = new SnapshotsViewModel(settings, folder, () => Task.FromResult<AlertEntry?>(null));
            var sample = SnapshotJson.Write(SampleComputer.Snapshot, settings);
            folder.Save(sample, DateTimeOffset.UnixEpoch);
            folder.Save(sample, DateTimeOffset.UnixEpoch.AddDays(1));
            await page.RefreshAsync();
            Assert.True(page.CanCompare);
            denied = true;
            await page.RefreshAsync();
            Assert.Empty(page.Saved);
            Assert.False(page.CanCompare);
            Assert.Null(page.Before);
            Assert.Null(page.After);
            Assert.Null(page.ComparisonSummary);
            settings.HideIdentifiers.IsOn = !settings.HideIdentifiers.IsOn;
            Assert.Equal("Snapshot folder unavailable", page.EmptyTitle);
            Assert.DoesNotContain("private path", page.EmptyMessage, StringComparison.Ordinal);
            denied = false;
            await page.RefreshAsync();
            Assert.True(page.CanCompare);
            Assert.Equal(2, page.Saved.Count);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }
}
