using Vaporsoft.Miru.ViewModels;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks the page with the processes.</summary>
public sealed class ProcessTests
{
    /// <summary>The page.</summary>
    private readonly ProcessesViewModel _page;

    /// <summary>The application.</summary>
    private readonly MainViewModel _main = SampleApplication.Create();

    /// <summary>Shows the first reading.</summary>
    public ProcessTests()
    {
        _page = _main.Processes;
        _main.Show(SampleComputer.Snapshot);
    }

    /// <summary>The load needs two readings, because the system only counts time.</summary>
    [Fact]
    public void LoadComesFromTwoReadings()
    {
        Assert.All(_page.Visible, row => Assert.Null(row.Load));
        _main.Show(SampleComputer.Later);
        Assert.Equal(4.1, Find("code.exe").Load!.Value, 2);
        Assert.Equal(0, Find("svchost.exe").Load);
        Assert.Null(Find("miru.exe").Load);
    }

    /// <summary>The idle time of the processor is not a process.</summary>
    [Fact]
    public void IdleIsNotAProcess()
    {
        Assert.DoesNotContain(_page.Visible, row => row.Process.ProcessId == 0);
        Assert.Equal("5 running", _page.Shown);
    }

    /// <summary>A new reading keeps the row, the highlight and the search.</summary>
    [Fact]
    public void ReadingKeepsTheSelection()
    {
        _page.Query = "exe";
        _page.Selected = Find("explorer.exe");
        var row = _page.Selected;

        _main.Show(SampleComputer.Later);

        Assert.Same(row, _page.Selected);
        Assert.Same(row, _page.Current);
        Assert.Equal("exe", _page.Query);
        Assert.Contains(_page.Shared, value => value is { Name: "Processor", Value: "0.4%" });
    }

    /// <summary>The details of a process stay when it ends.</summary>
    [Fact]
    public void DetailsStayWhenAProcessEnds()
    {
        _page.Selected = Find("chrome.exe");
        _main.Show(new() { Processes = SampleComputer.Ok("Win32_Process", new[] { SampleComputer.Process("code.exe", 18240, 7044, 1, 0, 1, 1, 8, 0, 0, null) }) });
        Assert.Null(_page.Selected);
        Assert.Equal("chrome.exe", _page.Current!.Process.Name);
        Assert.True(_page.HasEnded);
    }

    /// <summary>What an administrator could read stays, because the next reading can’t see it.</summary>
    [Fact]
    public void AdministratorValuesStay()
    {
        var row = _page.Selected = Find("MsMpEng.exe");
        Assert.Equal("Path not reported", _page.Path);
        _main.Show(new() { Processes = SampleComputer.Ok("Win32_Process", new[] { SampleComputer.Process("MsMpEng.exe", 4180, 912, 1, 0, 1, 1, 8, 0, 0, @"C:\Sample\MsMpEng.exe") }) });
        Assert.Equal(@"C:\Sample\MsMpEng.exe", _page.Path);
        _main.Show(SampleComputer.Snapshot);
        Assert.Same(row, _page.Selected);
        Assert.Equal(@"C:\Sample\MsMpEng.exe", _page.Path);
    }

    /// <summary>The page says why it is empty.</summary>
    [Fact]
    public void EmptyPageSaysWhy()
    {
        _page.Query = "no process has this name";
        Assert.Equal("Nothing found", _page.EmptyTitle);
        _page.Query = string.Empty;

        _main.Settings.Readings.Single(reading => reading.Title == "Software").IsOn = false;
        Assert.Equal((true, "Processes are turned off"), (_page.IsEmpty, _page.EmptyTitle));
        _main.Settings.Readings.Single(reading => reading.Title == "Software").IsOn = true;
        Assert.Equal("Reading…", _page.EmptyTitle);

        _main.Show(new() { Processes = SnapshotResult<ProcessSnapshot[]>.Fail("Win32_Process", "The RPC server is unavailable.", 1) });
        Assert.Contains("The RPC server is unavailable.", _page.EmptyMessage, StringComparison.Ordinal);
    }

    /// <summary>Finds a process.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The row.</returns>
    private ProcessRow Find(string name) => _page.Visible.Single(row => row.Process.Name == name);
}
