using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.ViewModels.Settings;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Draws every screen in both themes and checks that everything fits. Set MIRU_SCREENSHOTS to a folder to keep the pictures.</summary>
public sealed class ScreenTests : IDisposable
{
    /// <summary>The size that the window opens with.</summary>
    private static readonly Size Usual = new(1440, 920);

    /// <summary>The smallest size of the window.</summary>
    private static readonly Size Smallest = new(1280, 720);

    /// <summary>What does not fit, on every screen of the test.</summary>
    private readonly List<string> _faults = [];

    /// <summary>The themes.</summary>
    public static TheoryData<string> Themes => ["Light", "Dark"];

    /// <summary>Every kind of hardware fits with labels.</summary>
    /// <param name="theme">The theme.</param>
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void HardwareFits(string theme)
    {
        var main = Create();
        main.PageIndex = 1;
        CheckEach(main, theme, "hardware", main.Hardware.Nav);
    }

    /// <summary>Every kind of hardware fits with the names of the properties, which are longer.</summary>
    /// <param name="theme">The theme.</param>
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void HardwareFitsWithProperties(string theme)
    {
        var main = Create();
        main.PageIndex = 1;
        main.Settings.ValueNames.Selected = "Properties";
        CheckEach(main, theme, "hardware-properties", main.Hardware.Nav);
    }

    /// <summary>Every page of the settings fits.</summary>
    /// <param name="theme">The theme.</param>
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void SettingsFit(string theme)
    {
        var main = Create();
        main.PageIndex = 4;
        main.Settings.Readings[0].IsOpen = true;
        CheckEach(main, theme, "settings", main.SettingsPages.Nav);
    }

    /// <summary>Each overview page fits the available area.</summary>
    /// <param name="theme">The theme.</param>
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void OverviewFits(string theme)
    {
        var main = Create();
        for (var i = 0; i < OverviewViewModel.SectionNames.Count; i++)
        {
            main.Overview.SectionIndex = i;
            Check(new MainWindow { DataContext = main }, theme, $"overview-{i + 1}", Usual, Smallest);
        }
    }

    /// <summary>Everything fits before the first reading, and when every reading failed.</summary>
    /// <param name="theme">The theme.</param>
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void MissingValuesFit(string theme)
    {
        var main = SampleApplication.Create();
        Check(new MainWindow { DataContext = main }, theme, "overview-waiting", Usual, Smallest);
        main.PageIndex = 2;
        Check(new MainWindow { DataContext = main }, theme, "processes-waiting", Usual);
        Check(new Window { Content = new AlertsView(), DataContext = main, SizeToContent = SizeToContent.WidthAndHeight, Padding = new Thickness(16) }, theme, "alerts-empty");
        main.Show(new()
        {
            Bios = SnapshotResult<BiosSnapshot>.Ok(new() { Manufacturer = "Sample" }, "/sys", 1, ["Access to the path '/sys/class/dmi/id/product_serial' is denied."]),
            PhysicalMemory = SnapshotResult<PhysicalMemorySnapshot[]>.Fail("/sys", "The table is damaged.", 1),
        });
        main.PageIndex = 1;
        main.Hardware.Open(main.Hardware.Pages.Single(page => page.Kind.Id == "bios"));
        Check(new MainWindow { DataContext = main }, theme, "hardware-partial", Usual, Smallest);
        main.Hardware.Open(main.Hardware.Pages.Single(page => page.Kind.Id == "ram"));
        Check(new MainWindow { DataContext = main }, theme, "hardware-failed", Usual, Smallest);
    }

    /// <summary>The processes fit, also when a search finds nothing.</summary>
    /// <param name="theme">The theme.</param>
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void ProcessesFit(string theme)
    {
        var main = Create();
        main.PageIndex = 2;
        Check(new MainWindow { DataContext = main }, theme, "processes", Usual, Smallest);
        ((ProcessesViewModel)main.Page).Query = "nothing has this name";
        Check(new MainWindow { DataContext = main }, theme, "processes-empty", Usual);
    }

    /// <summary>The comparison of two snapshots fits, also when there is nothing to compare.</summary>
    /// <param name="theme">The theme.</param>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public async Task SnapshotsFit(string theme)
    {
        var folder = Directory.CreateTempSubdirectory("miru-").FullName;
        try
        {
            var computer = SampleComputer.Snapshot;
            var main = new MainViewModel(
                options =>
                {
                    var collector = new FakeCollector(options);
                    collector.Send(computer);
                    return collector;
                },
                snapshots: folder)
            {
                PageIndex = 3,
            };
            await main.Snapshots.RefreshAsync();
            Check(new MainWindow { DataContext = main }, theme, "snapshots-empty", Usual, Smallest);

            await main.SaveSnapshotAsync(SampleComputer.ReadAt);
            await main.SaveSnapshotAsync(SampleComputer.ReadAt.AddDays(1));
            await main.Snapshots.RefreshAsync();
            Check(new MainWindow { DataContext = main }, theme, "snapshots-same", Usual);

            computer = SnapshotMerge.Combine(
                computer,
                new()
                {
                    Volumes = SampleComputer.Ok("Win32_Volume", new[] { SampleComputer.Volume("C:", "System", 1_000_000_000_000, 90_000_000_000, "NTFS", isBoot: true) }),
                    Bios = SampleComputer.Ok("Win32_BIOS", new BiosSnapshot { Manufacturer = "American Megatrends Inc.", BiosVersion = ["2007"] }),
                    PhysicalMemory = SnapshotResult<PhysicalMemorySnapshot[]>.Fail("Win32_PhysicalMemory", "The table is damaged.", 1),
                },
                SnapshotTypes.All);
            await main.SaveSnapshotAsync(SampleComputer.ReadAt.AddDays(2));
            (main.Snapshots.Before, main.Snapshots.After) = (null, null);
            await main.Snapshots.RefreshAsync();
            Check(new MainWindow { DataContext = main }, theme, "snapshots", Usual, Smallest);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>The alerts and the windows of the tray fit.</summary>
    /// <param name="theme">The theme.</param>
    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void SmallWindowsFit(string theme)
    {
        var main = Create();
        Check(new Window { Content = new AlertsView(), DataContext = main, SizeToContent = SizeToContent.WidthAndHeight, Padding = new Thickness(16) }, theme, "alerts");
        Check(new QuickViewWindow(new RelayCommand(() => { })) { DataContext = main }, theme, "quick-view");
        Check(new PinnedWindow { DataContext = main }, theme, "pinned");
        var menu = new MenuFlyoutPresenter { ItemsSource = new Control[] { new MenuItem { Header = "Open Miru" }, new Separator(), new MenuItem { Header = "Pause reading" } } };
        Check(new Window { Content = menu, SizeToContent = SizeToContent.WidthAndHeight, Padding = new Thickness(16) }, theme, "menu");
    }

    /// <summary>Fails the test when something did not fit. All screens are drawn first, so one run shows every fault.</summary>
    public void Dispose() => Assert.True(_faults.Count == 0, string.Join('\n', _faults));

    /// <summary>Creates the application with the sample computer.</summary>
    /// <returns>The view model.</returns>
    private static MainViewModel Create()
    {
        var main = SampleApplication.Show();
        main.Settings.Readings.Single(reading => reading.Title == "System").IsOn = true;
        main.Show(SampleComputer.Snapshot);
        return main;
    }

    /// <summary>Checks every page in a sidebar.</summary>
    /// <param name="main">The view model.</param>
    /// <param name="theme">The theme.</param>
    /// <param name="name">The name for the pictures.</param>
    /// <param name="nav">The sidebar.</param>
    private void CheckEach(MainViewModel main, string theme, string name, NavList nav)
    {
        foreach (var item in nav.Visible)
        {
            nav.Selected = item;
            var file = $"{name}-{item.Name.ToLowerInvariant().Replace(' ', '-')}";
            Check(new MainWindow { DataContext = main }, theme, file, Usual, Smallest);
        }
    }

    /// <summary>Draws a window at each size and notes what does not fit.</summary>
    /// <param name="window">The window.</param>
    /// <param name="theme">The theme.</param>
    /// <param name="name">The name for the picture.</param>
    /// <param name="sizes">The sizes, or none for the size of the content.</param>
    private void Check(Window window, string theme, string name, params Size[] sizes)
    {
        Application.Current!.RequestedThemeVariant = theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        window.Show();
        foreach (var size in sizes.DefaultIfEmpty())
        {
            if (size != default)
            {
                (window.Width, window.Height) = (size.Width, size.Height);
            }

            Dispatcher.UIThread.RunJobs();
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            if (Environment.GetEnvironmentVariable("MIRU_SCREENSHOTS") is { Length: > 0 } folder)
            {
                frame.Save(Path.Combine(Directory.CreateDirectory(Path.Combine(folder, theme)).FullName, $"{name}{(size == Smallest ? "-small" : string.Empty)}.png"), new PngBitmapEncoderOptions());
            }

            _faults.AddRange(CutOff.Find(window).Select(fault => $"{name} at {window.Width}: {fault}"));
        }

        window.Close();
    }
}
