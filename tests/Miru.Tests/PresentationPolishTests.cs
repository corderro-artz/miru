using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks status presentation, actual device selection lifecycle, and initial window fitting.</summary>
public sealed class PresentationPolishTests
{
    /// <summary>The default window does not exceed available DIPs unless the explicit minimum requires it.</summary>
    /// <param name="width">The physical work-area width.</param>
    /// <param name="height">The physical work-area height.</param>
    /// <param name="scale">The physical-to-logical ratio.</param>
    /// <param name="expectedWidth">The desired final width.</param>
    /// <param name="expectedHeight">The desired final height.</param>
    [Theory]
    [InlineData(1920, 1080, 1, 1440, 920)]
    [InlineData(1280, 720, 1, 1280, 720)]
    [InlineData(1920, 1080, 1.5, 1280, 720)]
    [InlineData(1600, 900, 1.25, 1280, 720)]
    [InlineData(1024, 640, 1, 1280, 720)]
    [InlineData(1400, 800, 1, 1400, 800)]
    [InlineData(0, 0, 0, 1440, 920)]
    public void InitialWindowFits(int width, int height, double scale, int expectedWidth, int expectedHeight)
    {
        Assert.Equal(new Size(expectedWidth, expectedHeight),
            MainWindow.InitialSize(new(1440, 920), new(1280, 720), new(width, height), scale));
    }

    /// <summary>Uses a lone unmarked output and the framework's selected multi-output screen, not an arbitrary fallback.</summary>
    [Fact]
    public void InitialWindowUsesReportedFallbacks()
    {
        var normal = new Size(1440, 920);
        var minimum = new Size(1280, 720);
        var lone = (new PixelSize(1280, 720), 1d);
        var larger = (new PixelSize(1600, 1000), 1d);
        var invalid = (new PixelSize(0, 0), 1d);
        Assert.Equal(minimum, MainWindow.InitialSizeFromScreens(normal, minimum, null, [lone], Unneeded));
        Assert.Equal(normal, MainWindow.InitialSizeFromScreens(normal, minimum, null, [], Unneeded));
        Assert.Equal(normal, MainWindow.InitialSizeFromScreens(normal, minimum, larger, [lone, larger], Unneeded));
        Assert.Equal(minimum, MainWindow.InitialSizeFromScreens(normal, minimum, invalid, [lone], Unneeded));
        Assert.Equal(minimum, MainWindow.InitialSizeFromScreens(normal, minimum, null, [lone, larger], () => lone));
        Assert.Equal(normal, MainWindow.InitialSizeFromScreens(normal, minimum, null, [lone, larger], () => null));
        Assert.Equal(normal, MainWindow.InitialSizeFromScreens(normal, minimum, null, [invalid], Unneeded));

        static (PixelSize, double)? Unneeded() => throw new InvalidOperationException("A window lookup is unnecessary.");
    }

    /// <summary>About reports the actual pinned package instead of a staged assembly's base release number.</summary>
    [Fact]
    public void AboutReportsThePinnedSharedPackage()
    {
        var pin = typeof(MainWindow).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "DesignSystemPackageVersion").Value;
        Assert.False(string.IsNullOrEmpty(pin));
        var version = SampleApplication.Create().Settings.Pages.Single(page => page.Name == "About").Sections
            .SelectMany(section => section.Settings).OfType<Vaporsoft.Miru.ViewModels.Settings.FactSetting>().Single(fact => fact.Title == "Vaporsoft design system").Value;
        Assert.Equal(pin, version);
    }

    /// <summary>Waiting and absent values stay neutral rather than implying completed load or hardware reads.</summary>
    [AvaloniaFact]
    public void UnavailableReadingsAreNotGreen()
    {
        var main = SampleApplication.Create();
        var window = new MainWindow { DataContext = main };
        window.Show();
        try
        {
            Draw();
            var stamp = window.GetVisualDescendants().OfType<Status>().Single(status => status.IsEffectivelyVisible && Equals(status.Content, "Waiting for first reading"));
            Assert.Equal(StatusKind.Neutral, stamp.Kind);
            Assert.False(main.Live.HasLoad);
            var monitor = main.Hardware.Pages.Single(page => page.Kind.Id == "mon");
            Assert.Equal(StatusKind.Neutral, monitor.StatusTone);
            main.PageIndex = 1;
            main.Hardware.Open(monitor);
            Draw();
            Assert.DoesNotContain(window.GetVisualDescendants().OfType<ItemNavigator>(), n => n.IsEffectivelyVisible);
            main.Show(new() { DesktopMonitors = SnapshotResult<DesktopMonitorSnapshot[]>.Fail("sample", "Test failure", 1) });
            Draw();
            Assert.Equal(StatusKind.Danger, monitor.StatusTone);
            Assert.DoesNotContain(window.GetVisualDescendants().OfType<ItemNavigator>(), n => n.IsEffectivelyVisible);
            main.Show(Read([]));
            Draw();
            Assert.Equal(StatusKind.Neutral, monitor.StatusTone);
            main.Show(Read(Pair()));
            Draw();
            Assert.Equal(StatusKind.Ok, monitor.StatusTone);
            Assert.Contains(window.GetVisualDescendants().OfType<ItemNavigator>(), n => n.IsEffectivelyVisible);
            main.Show(SampleComputer.Snapshot);
            Draw();
            Assert.True(main.Live.HasLoad);
            Assert.Contains(window.GetVisualDescendants().OfType<Status>(), status => status.IsEffectivelyVisible && status.Kind == StatusKind.Ok && status.Content is string label && label.StartsWith("Reading the load", StringComparison.Ordinal));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Only a genuine user navigation changes the selected physical monitor, not category detach/rebind.</summary>
    [AvaloniaFact]
    public void HardwareSelectionSurvivesChangingCategories()
    {
        var main = SampleApplication.Create();
        var pair = Pair();
        main.Show(Read(pair));
        var displays = main.Hardware.Pages.Single(page => page.Kind.Id == "mon");
        var processor = main.Hardware.Pages.Single(page => page.Kind.Id == "cpu");
        main.PageIndex = 1;
        main.Hardware.Open(displays);
        var window = new MainWindow { DataContext = main };
        window.Show();
        var transitions = new List<string>();
        try
        {
            Draw();
            var nav = Navigator(window, displays);
            nav.Focus(NavigationMethod.Directional);
            window.KeyPress(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
            window.KeyRelease(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
            Draw();
            Assert.Equal(1, displays.SelectedIndex);
            var selected = displays.Part;
            transitions.Add($"Before leave: navigator {nav.ItemCount}/{nav.SelectedIndex}; model {displays.Parts.Count}/{displays.SelectedIndex}, {displays.Part}");
            // Reproduce the native attached-template sequence: incoming category
            // count clamps ahead of the old source binding leaving. Programmatic
            // coercion must never change the host's selected monitor.
            nav.SetCurrentValue(ItemNavigator.ItemCountProperty, 1);
            Draw();
            Assert.Equal(0, nav.SelectedIndex);
            Assert.Equal(1, displays.SelectedIndex);
            nav.SetCurrentValue(ItemNavigator.ItemCountProperty, displays.Parts.Count);
            nav.SetCurrentValue(ItemNavigator.SelectedIndexProperty, displays.SelectedIndex);
            Draw();

            nav.PropertyChanged += (_, change) =>
            {
                if (change.Property.Name is "ItemCount" or "SelectedIndex" or "DataContext")
                {
                    transitions.Add($"Navigator {change.Property.Name}: {nav.ItemCount}/{nav.SelectedIndex}; data context {nav.DataContext?.GetType().Name ?? "null"}; model {displays.SelectedIndex}, {displays.Part}");
                }
            };
            displays.PropertyChanged += (_, change) =>
            {
                if (change.PropertyName is nameof(HardwarePage.Part) or nameof(HardwarePage.SelectedIndex))
                {
                    transitions.Add($"Model {change.PropertyName}: {displays.Parts.Count}/{displays.SelectedIndex}, {displays.Part}; navigator {nav.ItemCount}/{nav.SelectedIndex}");
                }
            };
            main.Hardware.Open(processor);
            Draw();
            transitions.Add($"After leave: navigator {nav.ItemCount}/{nav.SelectedIndex}; model {displays.Parts.Count}/{displays.SelectedIndex}, {displays.Part}");
            main.Hardware.Open(displays);
            Draw();
            transitions.Add($"After return: navigator {Navigator(window, displays).ItemCount}/{Navigator(window, displays).SelectedIndex}; model {displays.Parts.Count}/{displays.SelectedIndex}, {displays.Part}");
            Assert.True(selected == displays.Part && displays.SelectedIndex == 1 && Navigator(window, displays).SelectedIndex == 1, string.Join(Environment.NewLine, transitions));
            WindowKey(window, Navigator(window, displays), Key.Home, PhysicalKey.Home);
            Assert.Equal(0, displays.SelectedIndex);
            WindowKey(window, Navigator(window, displays), Key.End, PhysicalKey.End);
            main.Show(Read([.. pair.Reverse()]));
            Draw();
            Assert.Equal(0, displays.SelectedIndex);
            Assert.Contains("3440", displays.CardFacts.Single(v => v.Name == "Active mode").Value.Replace(",", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Device selectors do not leave focus stranded when a live reading loses every device.</summary>
    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void VanishingDeviceSelectorRecoversFocus(int page)
    {
        var main = SampleApplication.Show();
        main.Show(Read(Pair()));
        var display = main.Hardware.Pages.Single(item => item.Kind.Id == "mon");
        main.PageIndex = page;
        if (page == 1)
        {
            main.Hardware.Open(display);
        }

        var window = new MainWindow { DataContext = main };
        window.Show();
        try
        {
            Draw();
            var navigator = Navigator(window, display);
            Assert.True(navigator.Focus(NavigationMethod.Directional));
            main.Show(Read([]));
            Draw();
            Assert.False(navigator.IsEffectivelyVisible);
            var focused = Assert.IsAssignableFrom<Control>(window.FocusManager!.GetFocusedElement());
            Assert.True(focused.IsEffectivelyVisible && focused != navigator);
            Assert.Contains(":focus-visible", focused.Classes);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>A pair of distinct physical displays with the same friendly name.</summary>
    /// <returns>Two synthetic monitors.</returns>
    private static DesktopMonitorSnapshot[] Pair() =>
    [
        new() { Name = "Matching panel", DisplayId = "target-a", ActivePixelWidth = 2560, ActivePixelHeight = 1440, IsActive = true, RefreshRateHz = 165 },
        new() { Name = "Matching panel", DisplayId = "target-b", ActivePixelWidth = 3440, ActivePixelHeight = 1440, IsActive = true, IsPrimary = true, RefreshRateHz = 180 },
    ];

    /// <summary>Builds a monitor observation.</summary>
    /// <param name="monitors">The reported monitors.</param>
    /// <returns>The synthetic observation.</returns>
    private static MachineSnapshot Read(DesktopMonitorSnapshot[] monitors) => new() { DesktopMonitors = SampleComputer.Ok("sample", monitors) };

    /// <summary>Locates the actual visible shared navigator for a category.</summary>
    /// <param name="window">The normal application window.</param>
    /// <param name="page">The selected hardware category.</param>
    /// <returns>The shared navigator.</returns>
    private static ItemNavigator Navigator(MainWindow window, HardwarePage page) => window.GetVisualDescendants().OfType<ItemNavigator>().Single(nav => nav.IsEffectivelyVisible && ReferenceEquals(nav.DataContext, page));

    /// <summary>Invokes a real keyboard action on a device selector.</summary>
    /// <param name="window">The test window.</param>
    /// <param name="nav">The selector.</param>
    /// <param name="key">The navigation key.</param>
    /// <param name="physical">The physical key.</param>
    private static void WindowKey(MainWindow window, ItemNavigator nav, Key key, PhysicalKey physical)
    {
        nav.Focus(NavigationMethod.Directional);
        window.KeyPress(key, RawInputModifiers.None, physical, null);
        window.KeyRelease(key, RawInputModifiers.None, physical, null);
        Draw();
    }

    /// <summary>Commits native-framework layout and binding jobs.</summary>
    private static void Draw() => Dispatcher.UIThread.RunJobs();
}
