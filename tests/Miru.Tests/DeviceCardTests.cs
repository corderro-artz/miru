using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.Reading;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Integrates the released navigator with the actual Overview and Hardware pages.</summary>
public sealed class DeviceCardTests
{
    /// <summary>Every count reaches the shared control without changing selection during refresh.</summary>
    /// <param name="count">The number of reported outputs.</param>
    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(12)]
    [InlineData(50)]
    public void NavigatorReconcilesTheInventory(int count)
    {
        var main = SampleApplication.Create();
        var monitors = Enumerable.Range(0, count).Select(index => Monitor(index, "session")).ToArray();
        main.Show(Read(monitors));
        var page = main.Overview.Components.Single(card => card.Kind.Id == "mon");
        var window = new MainWindow { DataContext = main };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var inline = window.GetVisualDescendants().OfType<ItemNavigator>().Single(nav => nav.DataContext == page);
            Assert.Equal((count, count == 0 ? -1 : 0), (inline.ItemCount, inline.SelectedIndex));
            if (count == 0)
            {
                Assert.Empty(page.CardFacts);
                return;
            }

            inline.Focus();
            window.KeyPress(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
            window.KeyRelease(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(count - 1, page.SelectedIndex);
            var selected = page.CardTitle;
            main.Show(Read([.. monitors.Reverse()]));
            Assert.Equal((0, selected), (page.SelectedIndex, page.CardTitle));
            main.Hardware.Open(page);
            var switcher = window.GetVisualDescendants().OfType<ViewSwitcher>().Single();
            Assert.Equal(5, switcher.ItemsSource!.Cast<object>().Count());
            switcher.SelectedIndex = 4;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(main.SettingsPages, main.Page);
            switcher.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, main.PageIndex);
            var framed = window.GetVisualDescendants().OfType<ItemNavigator>().Single(nav => nav.IsEffectivelyVisible);
            Assert.Equal((count, 0), (framed.ItemCount, framed.SelectedIndex));
            if (count > 1)
            {
                framed.Focus();
                window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
                window.KeyRelease(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
                Assert.Equal(1, page.SelectedIndex);
            }

            main.Show(Read([]));
            Assert.Equal((-1, 0), (page.SelectedIndex, framed.ItemCount));
            main.Show(Read([monitors[0]]));
            Assert.Equal((0, 1), (page.SelectedIndex, framed.ItemCount));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Current, preferred, and legacy dimensions have distinct meanings; links require evidence.</summary>
    [Fact]
    public void ModeAndAdapterNeedTheirOwnEvidence()
    {
        var main = SampleApplication.Create();
        var active = Monitor(0, "current");
        var snapshot = new MachineSnapshot { DesktopMonitors = Read([active, new() { Name = "Legacy", ScreenWidth = 9999, PreferredPixelWidth = 1920, PreferredPixelHeight = 1080 }]).DesktopMonitors,
            VideoControllers = SampleComputer.Ok("GPU", new VideoControllerSnapshot[] { new() { Name = "Integrated", AdapterId = "gpu-local", CurrentHorizontalResolution = 6000 } }) };
        main.Show(snapshot);
        var page = main.Overview.Components.Single(card => card.Kind.Id == "mon");
        Assert.Contains(page.CardFacts, fact => fact.Name == "Nominal refresh" && fact.Value == "59.94 Hz");
        Assert.Contains(page.Shared, fact => fact.Name == "Graphics adapter" && fact.Value == "Integrated");
        page.SelectedIndex = 1;
        Assert.Contains(page.CardFacts, fact => fact.Name == "Active mode" && fact.Value == "Not reported");
        Assert.DoesNotContain(page.Shared, fact => fact.Name == "Graphics adapter");
    }

    /// <summary>Updated session keys must not look like monitor replacements in saved snapshots.</summary>
    [Fact]
    public void SessionKeysAreNotHistoricalIdentity()
    {
        var monitors = Enumerable.Range(0, 2).Select(i => Monitor(i, "first")).ToArray();
        var after = Enumerable.Range(0, 2).Reverse().Select(i => Monitor(i, "second")).ToArray();
        var type = HardwareCatalog.Types.Single(t => t.Id == "mon");
        Assert.False(HardwareChange.Find(type, Read(monitors), Read(after), SampleApplication.Create().Settings)!.IsDifferent);
        Assert.True(HardwareChange.Find(type, Read(monitors), Read([Monitor(0, "new"), Monitor(8, "new")]), SampleApplication.Create().Settings)!.Incomplete);
        after = [.. Enumerable.Range(0, 2).Select(i => Monitor(i, null))];

        Assert.False(HardwareChange.Find(type, Read(monitors), Read(after), SampleApplication.Create().Settings)!.IsDifferent);
    }

    /// <summary>Identifiers in ostensibly public connection names never bypass current privacy settings.</summary>
    [Fact]
    public void CardsRespectIdentifierSettings()
    {
        const string mac = "B2:41:5B:86:17:20";
        var main = SampleApplication.Create();
        main.Show(new() { NetworkAdapters = SampleComputer.Ok("net", new NetworkAdapterSnapshot[] { new() { Name = "Lan", NetConnectionId = $"Port {mac}" } }) });
        var card = main.Overview.Components.Single(p => p.Kind.Id == "net");
        Assert.DoesNotContain(mac, string.Join(' ', card.CardFacts.Select(v => v.Value)), StringComparison.OrdinalIgnoreCase);
        main.Settings.HideIdentifiers.IsOn = false;
        Assert.Contains(mac, string.Join(' ', card.CardFacts.Select(v => v.Value)), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Whether the caller explicitly requested a native display inventory receipt.</summary>
    public static bool NativeDisplayRequested => Environment.GetEnvironmentVariable("MIRU_NATIVE_DISPLAY_QA") == "1";

    /// <summary>Checks the real collector through both pages, without opening a user-facing window.</summary>
    [AvaloniaFact(Skip = "Opt-in live display inventory", SkipUnless = nameof(NativeDisplayRequested))]
    public async Task NativeDisplayReceipt()
    {
        var snapshot = await Collectors.Create(new() { Types = SnapshotTypes.DesktopMonitors | SnapshotTypes.VideoControllers }).CollectAsync();
        Assert.True(snapshot.DesktopMonitors?.Success);
        var outputs = snapshot.DesktopMonitors!.Data!;
        Assert.NotEmpty(outputs);
        var main = SampleApplication.Create();
        // Keep the actual display and adapter records, but never place the host name in exported evidence.
        main.Show(new() { MachineName = "Display verification", DesktopMonitors = snapshot.DesktopMonitors, VideoControllers = snapshot.VideoControllers });
        var page = main.Overview.Components.Single(p => p.Kind.Id == "mon");
        Assert.Equal(outputs.Length, page.Parts.Count);
        var window = new MainWindow { DataContext = main, Width = 1440, Height = 920 };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var nav = window.GetVisualDescendants().OfType<ItemNavigator>().Single(control => control.DataContext == page);
            var receipt = new List<string>();
            for (var i = 0; i < outputs.Length; i++)
            {
                nav.SelectedIndex = i;
                Dispatcher.UIThread.RunJobs();
                var actual = outputs[i];
                var mode = page.CardFacts.Single(f => f.Name == "Active mode").Value;
                var expected = actual.ActivePixelWidth is > 0 && actual.ActivePixelHeight is > 0
                    ? FormattableString.Invariant($"{actual.ActivePixelWidth} \u00d7 {actual.ActivePixelHeight}") : "Not reported";
                Assert.Equal(expected, mode);
                Assert.Equal(i, page.SelectedIndex);
                receipt.Add(FormattableString.Invariant($"Display {i + 1}/{outputs.Length}: {mode}; {actual.RefreshRateHz:0.###} Hz; primary={actual.IsPrimary}; linked GPU={page.Shared.Any(f => f.Name == "Graphics adapter")}"));
                if (Environment.GetEnvironmentVariable("MIRU_SCREENSHOTS") is { Length: > 0 } folder)
                {
                    var path = Directory.CreateDirectory(Path.Combine(folder, "NativeInventory")).FullName;
                    using var frame = window.CaptureRenderedFrame();
                    Assert.NotNull(frame);
                    frame.Save(Path.Combine(path, $"display-{i + 1}.png"), new PngBitmapEncoderOptions());
                    File.WriteAllLines(Path.Combine(path, "display-qa.txt"), receipt);
                }
            }
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Creates a distinguishable port on a same-model monitor.</summary>
    /// <param name="index">Unique within a read.</param>
    /// <param name="session">A session-local identity namespace.</param>
    /// <returns>One monitor.</returns>
    private static DesktopMonitorSnapshot Monitor(int index, string? session) => new()
    {
        Name = "Studio monitor", DisplayId = session is null ? null : $"{session}-{index:D2}", AdapterId = "gpu-local", ActivePixelWidth = 2560U + (uint)index, ActivePixelHeight = 1440,
        IsActive = true, IsPrimary = index == 0, RefreshRateHz = 59.94, ModeSource = "Test",
    };

    /// <summary>Creates a monitor-only reading.</summary>
    /// <param name="monitors">The current display targets.</param>
    /// <returns>A reading.</returns>
    private static MachineSnapshot Read(DesktopMonitorSnapshot[] monitors) => new() { DesktopMonitors = SampleComputer.Ok("Display topology", monitors) };
}
