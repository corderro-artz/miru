using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.Reading;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.ViewModels.Settings;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks how compact tools and detail pages describe unavailable or retained data.</summary>
public sealed class SecondarySurfaceTests
{
    /// <summary>A filtered process is not reported as ended; a partial reading cannot prove exit.</summary>
    [Fact]
    public void ProcessInspectionFollowsEvidence()
    {
        var main = SampleApplication.Show();
        var page = main.Processes;
        page.Selected = page.Visible.First(row => row.Process.Name != "code.exe");
        page.Query = "code.exe";
        Assert.Null(page.Selected);
        Assert.Equal("Outside the current filter", page.SelectionNote);
        var remaining = page.Visible.Single().Process;
        page.Query = string.Empty;
        Assert.Null(page.SelectionNote);
        main.Show(new() { Processes = SnapshotResult<ProcessSnapshot[]>.Ok([remaining], "sample", 1, ["Partial"]) });
        Assert.Equal("Not reported in this partial reading", page.SelectionNote);
        main.Show(new() { Processes = SampleComputer.Ok("sample", new[] { remaining }) });
        Assert.Equal("Ended since the last reading", page.SelectionNote);
    }

    /// <summary>A successful but empty process reading is not a failed search.</summary>
    [Fact]
    public void NoProcessesIsNotAnEmptyFilter()
    {
        var main = SampleApplication.Create();
        main.Show(new() { Processes = SampleComputer.Ok("sample", Array.Empty<ProcessSnapshot>()) });
        Assert.Equal("No processes reported", main.Processes.EmptyTitle);
        Assert.DoesNotContain("search", main.Processes.EmptyMessage, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Both tools use neutral waiting and paused states, and never render a zero meter for null.</summary>
    /// <param name="quick">Whether to check the quick or pinned window.</param>
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void TrayReadingStates(bool quick)
    {
        var main = SampleApplication.Create();
        Window window = quick ? new QuickViewWindow() : new PinnedWindow();
        window.DataContext = main;
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Waiting", VisibleStatus().Content);
            Assert.DoesNotContain(window.GetVisualDescendants().OfType<Meter>(), meter => meter.IsEffectivelyVisible);
            main.Show(SampleComputer.Snapshot);
            main.Show(SampleComputer.Later);
            Dispatcher.UIThread.RunJobs();
            Assert.IsType<TextBlock>(VisibleStatus().Content);
            Assert.InRange(window.Bounds.Height, 60, quick ? 440 : 240);
            Assert.Contains(window.GetVisualDescendants().OfType<Meter>(), meter => meter.IsEffectivelyVisible);
            main.Live.IsPaused = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Paused", VisibleStatus().Content);
        }
        finally
        {
            window.Close();
        }

        Status VisibleStatus() => Assert.Single(window.GetVisualDescendants().OfType<Status>(), status => status.IsEffectivelyVisible);
    }

    /// <summary>Mounts stay scrollable inside the compact tray, without displacing its main action.</summary>
    /// <param name="count">Number of mounted volumes arriving after the window opens.</param>
    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(12)]
    [InlineData(50)]
    public void QuickViewFitsChangingVolumeCounts(int count)
    {
        var main = SampleApplication.Create();
        var window = new QuickViewWindow { DataContext = main };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var volumes = Enumerable.Range(0, count).Select(i => SampleComputer.Volume($"V{i:00}", $"Volume {i:00}", 100, 50, "NTFS")).ToArray();
            main.Show(new() { Volumes = SampleComputer.Ok("sample", volumes) });
            Dispatcher.UIThread.RunJobs();
            var scroll = Assert.Single(window.GetVisualDescendants().OfType<ScrollViewer>(), viewer => AutomationProperties.GetName(viewer) == "Volume readings");
            Assert.Equal(count, main.Overview.Volumes.Count);
            Assert.Equal(count * 24, scroll.Extent.Height);
            Assert.InRange(scroll.Viewport.Height, 0, 144);
            scroll.Offset = new Vector(0, scroll.Extent.Height);
            Dispatcher.UIThread.RunJobs();
            using var frame = window.CaptureRenderedFrame();
            Assert.Equal(Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height), scroll.Offset.Y);
            var open = Assert.IsType<Button>(window.FindControl<Button>("OpenButton"));
            var at = Assert.IsType<Point>(open.TranslatePoint(default, window));
            Assert.InRange(at.Y + open.Bounds.Height, 1, window.Bounds.Height);
            Assert.InRange(window.Bounds.Height, 60, 360);
            var screen = window.Screens.Primary;
            Assert.NotNull(screen);
            var size = PixelSize.FromSize(window.Bounds.Size, screen.Scaling);
            Assert.InRange(window.Position.Y + size.Height, screen.WorkingArea.Y, screen.WorkingArea.Bottom);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Unmounting disks shrinks the tool without snapping a manually moved window back to the tray.</summary>
    [AvaloniaFact]
    public void QuickViewKeepsThePositionChosenByItsOwner()
    {
        var main = SampleApplication.Show();
        var window = new QuickViewWindow { DataContext = main };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var initialHeight = window.Bounds.Height;
            var chosen = window.Position - new PixelPoint(40, 40);
            window.Position = chosen;
            main.Show(new() { Volumes = SampleComputer.Ok("sample", Array.Empty<VolumeSnapshot>()) });
            Dispatcher.UIThread.RunJobs();
            using var frame = window.CaptureRenderedFrame();
            Assert.Equal(chosen, window.Position);
            Assert.Equal(initialHeight - 24 * SampleComputer.Snapshot.Volumes!.Data!.Length, window.Bounds.Height);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>The result distinguishes an unchanged comparable kind from no comparable data.</summary>
    /// <returns>A task that completes when two saved snapshots have been compared.</returns>
    [AvaloniaFact]
    public async Task ComparisonCoverageCountsOnlyCompleteCategories()
    {
        var directory = Directory.CreateTempSubdirectory("miru-coverage-");
        try
        {
            var files = new SnapshotFolder(() => directory.FullName);
            var settings = new AppSettings(directory.FullName);
            var page = new SnapshotsViewModel(settings, files, () => Task.FromResult<AlertEntry?>(null));
            var at = DateTimeOffset.UnixEpoch;
            var partial = new MachineSnapshot { Bios = SnapshotResult<BiosSnapshot>.Ok(new(), "sample", 1, ["Partial"]) };
            var bios = new MachineSnapshot { Bios = SampleComputer.Ok("sample", new BiosSnapshot { Manufacturer = "Example" }) };
            files.Save(SnapshotJson.Write(partial, settings), at);
            files.Save(SnapshotJson.Write(bios, settings), at.AddSeconds(1));
            await page.RefreshAsync();
            Assert.Equal("No complete categories to compare.", page.ComparisonSummary);
            Assert.NotNull(page.CoverageNote);
            Assert.Contains("partial", page.CoverageNote, StringComparison.Ordinal);
            files.Save(SnapshotJson.Write(bios, settings), at.AddSeconds(2));
            page.Before = null;
            page.After = null;
            await page.RefreshAsync();
            Assert.Equal("No changes in 1 compared category.", page.ComparisonSummary);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
