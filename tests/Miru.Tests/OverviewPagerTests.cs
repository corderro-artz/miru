using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Exercises a real overview window and routed pointer/keyboard input.</summary>
public sealed class OverviewPagerTests
{
    /// <summary>Precision input advances once per gesture; deliberate notches remain distinct.</summary>
    [Fact]
    public void TouchpadTailDoesNotPageAgain()
    {
        var wheel = new WheelSteps();
        Assert.Equal(0, wheel.Step(-0.3, 1000));
        Assert.Equal(0, wheel.Step(-0.3, 1010));
        Assert.Equal(1, wheel.Step(-0.3, 1020));
        Assert.All(Enumerable.Range(1, 20), i => Assert.Equal(0, wheel.Step(-0.2, (ulong)(1020 + (i * 10)))));
        Assert.Equal(-1, wheel.Step(0.9, 1450));
        Assert.Equal(1, wheel.Step(-1, 1800));
        Assert.Equal(1, wheel.Step(-1, 1817));
        Assert.All(Enumerable.Range(1, 10), i => Assert.Equal(0, wheel.Step(-0.4, (ulong)(1817 + (i * 9)))));
    }

    /// <summary>Wheel movement wraps both ways only within the lower area; keyboard selection is accessible.</summary>
    [AvaloniaFact]
    public void WheelAndKeyboardRoundRobin()
    {
        var main = SampleApplication.Show();
        var window = new MainWindow { DataContext = main };
        var reduced = Motion.IsReduced;
        Motion.IsReduced = true;
        window.Show();
        try
        {
            Draw();
            var tabs = window.GetVisualDescendants().OfType<PipsPager>().Single();
            var pips = tabs.GetVisualDescendants().OfType<ListBox>().Single();
            var deck = window.GetVisualDescendants().OfType<Grid>().Single(g => g.Name == "Deck");
            var host = window.GetVisualDescendants().OfType<TransitioningContentControl>().Single(p => p.Name == "Pane");
            var at = Assert.IsType<Point>(deck.TranslatePoint(new(18, 84), window));
            Assert.Equal(["Device inventory", "Load", "Volumes"], Enumerable.Range(0, 3).Select(i => AutomationProperties.GetName(pips.ContainerFromIndex(i)!)));
            Assert.Equal(0, main.Overview.SectionIndex);
            foreach (var (delta, index) in new[] { (-1, 1), (-1, 2), (-1, 0), (1, 2), (1, 1), (1, 0) })
            {
                Wheel(at, delta);
                Assert.Equal((index, index), (main.Overview.SectionIndex, tabs.SelectedPageIndex));
                Assert.Null(host.PageTransition);
            }

            // Over the fixed stats band there is no page wheel handling.
            Wheel(new(at.X, at.Y - 170), -1);
            Assert.Equal(0, tabs.SelectedPageIndex);

            var nav = window.GetVisualDescendants().OfType<ItemNavigator>().First(n => n.ItemCount > 1);
            nav.Focus();
            KeyInput(Key.Right, PhysicalKey.ArrowRight);
            Assert.Equal((1, 0), (nav.SelectedIndex, tabs.SelectedPageIndex));
            var selected = pips.ContainerFromIndex(0)!;
            selected.Focus();
            KeyInput(Key.Left, PhysicalKey.ArrowLeft);
            Assert.Contains(":focus-visible", pips.ContainerFromIndex(2)!.Classes);
            Assert.Equal(2, tabs.SelectedPageIndex);
            KeyInput(Key.Home, PhysicalKey.Home);
            Assert.Equal(0, tabs.SelectedPageIndex);
            KeyInput(Key.End, PhysicalKey.End);
            Assert.Equal(2, tabs.SelectedPageIndex);
            KeyInput(Key.Right, PhysicalKey.ArrowRight);
            Assert.Equal(0, tabs.SelectedPageIndex);
            Wheel(at, -1);
            Assert.Equal(1, tabs.SelectedPageIndex);
            Assert.Contains(":focus-visible", pips.ContainerFromIndex(1)!.Classes);
            Wheel(at, 1);
            Assert.Equal(0, tabs.SelectedPageIndex);
            main.PageIndex = 4;
            Draw();
            Wheel(at, -1);
            Assert.Equal(0, main.Overview.SectionIndex);
        }
        finally
        {
            window.Close();
            Motion.IsReduced = reduced;
        }

        void Wheel(Point where, int delta)
        {
            window.MouseWheel(where, new(0, delta), RawInputModifiers.None);
            Draw();
        }

        void KeyInput(Key key, PhysicalKey physical)
        {
            window.KeyPress(key, RawInputModifiers.None, physical, null);
            window.KeyRelease(key, RawInputModifiers.None, physical, null);
            Draw();
        }
    }

    /// <summary>Even during animation, a burst of input settles on the selected page in the requested direction.</summary>
    [AvaloniaFact]
    public async Task AnimatedWrapAndRapidInputSettle()
    {
        var main = SampleApplication.Show();
        var window = new MainWindow { DataContext = main };
        var reduced = Motion.IsReduced;
        Motion.IsReduced = false;
        window.Show();
        try
        {
            Draw();
            var host = window.GetVisualDescendants().OfType<TransitioningContentControl>().Single(p => p.Name == "Pane");
            var at = Assert.IsType<Point>(host.TranslatePoint(new(3, 3), window));
            foreach (var delta in new[] { 1, -1, -1, -1, -1 })
            {
                window.MouseWheel(at, new(0, delta), RawInputModifiers.None);
                Draw();
                Assert.Equal(delta > 0, host.IsTransitionReversed);
            }

            Assert.Equal(0, main.Overview.SectionIndex);
            await Task.Delay(320, TestContext.Current.CancellationToken);
            Draw();
            Assert.Contains(host.GetVisualDescendants().OfType<ItemNavigator>(), n => n.IsEffectivelyVisible);
            Assert.DoesNotContain(host.GetVisualDescendants().OfType<LineChart>(), chart => chart.IsEffectivelyVisible);
            Assert.DoesNotContain(host.GetVisualDescendants().OfType<Grid>(), rows => rows.IsEffectivelyVisible && AutomationProperties.GetName(rows) == "Volume rows");
        }
        finally
        {
            window.Close();
            Motion.IsReduced = reduced;
        }
    }

    /// <summary>All three page labels have room for the full shaped string and align with the lowered indicators.</summary>
    /// <param name="scale">Display scale.</param>
    /// <param name="width">Window width in DIPs.</param>
    /// <param name="height">Window height in DIPs.</param>
    [AvaloniaTheory]
    [InlineData(1, 1280, 720)]
    [InlineData(1.25, 1280, 720)]
    [InlineData(1.5, 1280, 720)]
    [InlineData(1, 1440, 920)]
    public void DeckHeadingFitsWholeSectionName(double scale, int width, int height)
    {
        var main = SampleApplication.Show();
        var window = new MainWindow { DataContext = main, Width = width, Height = height };
        window.Show();
        try
        {
            window.SetRenderScaling(scale);
            Draw();
            var pips = window.GetVisualDescendants().OfType<PipsPager>().Single();
            var heading = Assert.IsType<StackPanel>(pips.Parent);
            var deck = Assert.IsType<Grid>(heading.Parent);
            var title = heading.Children.OfType<TextBlock>().Single();
            foreach (var (index, name) in OverviewViewModel.SectionNames.Index())
            {
                main.Overview.SectionIndex = index;
                Draw();
                Assert.Equal(name, title.Text);
                var sample = new TextBlock
                {
                    FontFamily = title.FontFamily, FontSize = title.FontSize, FontWeight = title.FontWeight,
                    FontStretch = title.FontStretch, FontStyle = title.FontStyle, LetterSpacing = title.LetterSpacing,
                    Text = name,
                };
                sample.Measure(Size.Infinity);
                Assert.True(title.Bounds.Width - title.Padding.Left - title.Padding.Right >= sample.DesiredSize.Width - 0.01,
                    $"Clipped {name}: available {title.Bounds.Width - title.Padding.Left - title.Padding.Right}, required {sample.DesiredSize.Width}");
                var p = Assert.IsType<Point>(pips.TranslatePoint(default, deck));
                var t = Assert.IsType<Point>(title.TranslatePoint(default, deck));
                Assert.True(Math.Abs(p.Y + pips.Bounds.Height / 2 - t.Y - title.Bounds.Height / 2) <= 1);
                Assert.True(p.Y >= 5, $"Indicator row not lowered: {p.Y}");
                Assert.True(t.X - (p.X + pips.Bounds.Width) >= 7);
            }
        }
        finally { window.Close(); }
    }

    /// <summary>Every device and volume is accessible on complete finite pages with no inner scrolling.</summary>
    /// <param name="count">The number of volumes.</param>
    /// <param name="scale">The headless monitor scale.</param>
    [AvaloniaTheory]
    [InlineData(0, 1)]
    [InlineData(1, 1.25)]
    [InlineData(2, 1.5)]
    [InlineData(12, 1)]
    [InlineData(50, 1.25)]
    [InlineData(50, 1.5)]
    public void FiniteReadingPages(int count, double scale)
    {
        var main = SampleApplication.Create();
        main.Show(new() { Volumes = SampleComputer.Ok("sample", Enumerable.Range(0, count).Select(i => SampleComputer.Volume($"V{i:00}", $"Volume {i}", 100, 55, "NTFS")).ToArray()) });
        var window = new MainWindow { DataContext = main, Width = 1280, Height = 720 };
        var reduced = Motion.IsReduced;
        Motion.IsReduced = true;
        window.Show();
        try
        {
            window.SetRenderScaling(scale);
            Draw();
            Assert.Equal((1280d, 720d), (window.MinWidth, window.MinHeight));
            var tabs = window.GetVisualDescendants().OfType<PipsPager>().Single();
            var viewport = window.GetVisualDescendants().OfType<Grid>().Single(g => g.Name == "DeviceArea");
            Assert.True(viewport.Bounds.Height >= 212, $"The supported minimum must fit a whole 210-DIP card plus the 2-DIP bottom reserve; actual height {viewport.Bounds.Height}");
            var devices = new List<HardwarePage>();
            var devicePager = window.GetVisualDescendants().OfType<ItemNavigator>().Single(nav => AutomationProperties.GetName(nav) == "Device pages");
            var capacity = main.Overview.DevicePages.Items.Count;
            Assert.True(capacity >= 2);
            for (var i = 0; i < main.Overview.DevicePages.PageCount; i++)
            {
                devicePager.SelectedIndex = i;
                Draw();
                devices.AddRange(main.Overview.DevicePages.Items);
                var cards = viewport.GetVisualDescendants().OfType<Border>().Where(c => c.Height == 210).ToArray();
                Assert.Equal(main.Overview.DevicePages.Items.Count, cards.Length);
                Assert.All(cards, card => Fits(viewport, card));
                Assert.DoesNotContain(viewport.GetVisualDescendants(), v => v is ScrollViewer or ScrollBar);
            }

            Assert.Equal(main.Overview.Components, devices);
            main.Overview.SectionIndex = 2;
            Draw();
            viewport = window.GetVisualDescendants().OfType<Grid>().Single(g => g.Name == "VolumeArea");
            var meterPager = window.GetVisualDescendants().OfType<ItemNavigator>().Single(nav => AutomationProperties.GetName(nav) == "Volume pages");
            Assert.Equal(count, main.Overview.Volumes.Count);
            var volumeRows = new List<VolumeMeter>();
            var small = main.Overview.VolumePages.Items.Count;
            for (var page = 0; page < main.Overview.VolumePages.PageCount; page++)
            {
                meterPager.SelectedIndex = page;
                Draw();
                var slice = main.Overview.VolumePages.Items.ToArray();
                volumeRows.AddRange(slice);
                var rows = viewport.GetVisualDescendants().OfType<Grid>().Where(c => c.Height == 62).ToArray();
                Assert.Equal(slice.Length, rows.Length);
                Assert.All(rows, row => Fits(viewport, row));
            }

            Assert.Equal(main.Overview.Volumes, volumeRows);
            Assert.Equal(count > small, meterPager.IsEffectivelyVisible);
            Assert.DoesNotContain(viewport.GetVisualDescendants(), v => v is ScrollViewer or ScrollBar);
            var point = Assert.IsType<Point>(viewport.TranslatePoint(new(12, 12), window));
            var current = main.Overview.VolumePages.SelectedIndex;
            window.MouseWheel(point, new(0, -1), RawInputModifiers.Shift);
            Draw();
            Assert.Equal((2, current), (tabs.SelectedPageIndex, main.Overview.VolumePages.SelectedIndex));
            window.MouseWheel(point, new(0, -1), RawInputModifiers.None);
            Draw();
            Assert.Equal(0, tabs.SelectedPageIndex);
            main.Overview.SectionIndex = 2;
            Draw();
            Assert.Equal(current, main.Overview.VolumePages.SelectedIndex);
            main.PageIndex = 4;
            Draw();
            main.PageIndex = 0;
            Draw();
            Assert.Equal(current, main.Overview.VolumePages.SelectedIndex);
            var anchor = main.Overview.VolumePages.Items.FirstOrDefault();
            window.Width = 1440;
            window.Height = 920;
            Draw();
            if (anchor is not null)
            {
                Assert.Contains(anchor, main.Overview.VolumePages.Items);
            }

            if (count > 12)
            {
                Assert.True(main.Overview.VolumePages.Items.Count >= small || main.Overview.VolumePages.SelectedIndex == main.Overview.VolumePages.PageCount - 1);
            }

            main.Overview.SectionIndex = 1;
            Draw();
            var chart = window.GetVisualDescendants().OfType<LineChart>().Single();
            Assert.True(chart.Bounds.Height > 300);
            Assert.DoesNotContain(window.GetVisualDescendants().OfType<Section>(), section => section.Title == "All hardware");
        }
        finally
        {
            window.Close();
            Motion.IsReduced = reduced;
        }
    }

    /// <summary>Even a partial two-line device title and three facts leave the status and footer visibly separate.</summary>
    /// <param name="scale">The monitor scale.</param>
    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void PartialCardDoesNotOverlap(double scale)
    {
        var name = "UltraWide Professional Studio Reference HDR Cinema Panel Long Model Name";
        var main = SampleApplication.Create();
        var pair = new DesktopMonitorSnapshot[]
        {
            new() { Name = name, ActivePixelWidth = 3440, ActivePixelHeight = 1440, RefreshRateHz = 180, IsPrimary = true, IsActive = true, DisplayId = "first" },
            new() { Name = "Other monitor", ActivePixelWidth = 1920, ActivePixelHeight = 1080, RefreshRateHz = 60, IsActive = true, DisplayId = "other" },
        };
        main.Show(new() { DesktopMonitors = SnapshotResult<DesktopMonitorSnapshot[]>.Ok(pair, "sample", 1, ["Some readings unavailable"]) });
        var window = new MainWindow { DataContext = main, Width = 1280, Height = 720 };
        window.Show();
        try
        {
            window.SetRenderScaling(scale);
            Draw();
            var monitor = main.Overview.Components.Single(x => x.Kind.Id == "mon");
            Assert.True(monitor.HasGap);
            Assert.Equal(3, monitor.CardFacts.Count);
            for (var i = 0; i < main.Overview.DevicePages.PageCount && !main.Overview.DevicePages.Items.Contains(monitor); i++)
            {
                main.Overview.DevicePages.SelectedIndex = i;
                Draw();
            }

            var card = window.GetVisualDescendants().OfType<Border>().Single(x => x.Height == 210 && ReferenceEquals(x.DataContext, monitor));
            var navigator = card.GetVisualDescendants().OfType<ItemNavigator>().Single();
            var status = card.GetVisualDescendants().OfType<TextBlock>().Single(x => x.Text == "Incomplete");
            var title = card.GetVisualDescendants().OfType<TextBlock>().Single(x => x.Text == name);
            Assert.True(status.IsEffectivelyVisible);
            Assert.Equal("Incomplete reading", AutomationProperties.GetName(status));
            Assert.Equal(name, title.Text);
            var footer = Assert.IsType<Point>(navigator.TranslatePoint(default, card)).Y;
            var titleStart = Assert.IsType<Point>(title.TranslatePoint(default, card)).Y;
            var statusStart = Assert.IsType<Point>(status.TranslatePoint(default, card)).Y;
            Assert.True(statusStart + status.Bounds.Height <= titleStart + 0.75);
            var facts = card.GetVisualDescendants().OfType<TextBlock>().Where(x => x.DataContext is ValueRow && x.IsEffectivelyVisible).ToArray();
            Assert.Equal(6, facts.Length);
            foreach (var fact in facts)
            {
                var top = Assert.IsType<Point>(fact.TranslatePoint(default, card)).Y;
                Assert.True(top >= titleStart + title.Bounds.Height - 0.75);
                Assert.True(top + fact.Bounds.Height <= footer + 0.75, $"Fact {fact.Text} overlaps footer");
                Fits(card, fact);
            }

            Fits(card, navigator);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>The paging model retains identity on reorder/resize and clamps on shrink.</summary>
    [Fact]
    public void PageAnchorRetained()
    {
        var pages = new PageSlice<string>(item => item);
        pages.Fit(3);
        pages.Show(["a", "b", "c", "d", "e", "f", "g"]);
        pages.SelectedIndex = 1;
        Assert.Equal(["d", "e", "f"], pages.Items);
        pages.Fit(2);
        Assert.Contains("d", pages.Items);
        pages.Show(["g", "f", "e", "d", "c", "b", "a"]);
        Assert.Contains("d", pages.Items);
        pages.Show(["a"]);
        Assert.Equal((0, 1), (pages.SelectedIndex, pages.PageCount));
        Assert.Equal(["a"], pages.Items);
        pages.Show([]);
        Assert.Equal((-1, 0), (pages.SelectedIndex, pages.PageCount));
        Assert.Empty(pages.Items);
    }

    /// <summary>When shrinking readings no longer need a pager, focus returns to the active dot.</summary>
    [AvaloniaFact]
    public void ShrinkRecoversFocus()
    {
        var main = SampleApplication.Create();
        main.Show(new() { Volumes = SampleComputer.Ok("sample", Enumerable.Range(0, 20).Select(i => SampleComputer.Volume($"V{i}", $"Volume {i}", 100, 55, "NTFS")).ToArray()) });
        main.Overview.SectionIndex = 2;
        var window = new MainWindow { DataContext = main, Width = 1280, Height = 720 };
        window.Show();
        try
        {
            Draw();
            var pager = window.GetVisualDescendants().OfType<ItemNavigator>().Single(nav => AutomationProperties.GetName(nav) == "Volume pages");
            Assert.True(pager.Focus(NavigationMethod.Pointer));
            Assert.DoesNotContain(":focus-visible", pager.Classes);
            window.KeyPress(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
            window.KeyRelease(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
            Draw();
            Assert.Equal(pager.ItemCount - 1, pager.SelectedIndex);
            main.Show(new() { Volumes = SampleComputer.Ok("sample", new[] { SampleComputer.Volume("V0", "Volume 0", 100, 55, "NTFS") }) });
            Draw();
            Assert.False(pager.IsEffectivelyVisible);
            var pips = window.GetVisualDescendants().OfType<PipsPager>().Single();
            var list = pips.GetVisualDescendants().OfType<ListBox>().Single();
            Assert.Equal(2, pips.SelectedPageIndex);
            Assert.Contains(":focus-visible", list.ContainerFromIndex(2)!.Classes);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Asserts a complete item lies inside its actual viewport.</summary>
    /// <param name="viewport">The realized body area.</param>
    /// <param name="item">The item to check.</param>
    private static void Fits(Control viewport, Control item)
    {
        var at = Assert.IsType<Point>(item.TranslatePoint(default, viewport));
        Assert.True(at.X >= -0.75 && at.Y >= -0.75 && at.X + item.Bounds.Width <= viewport.Bounds.Width + 0.75 && at.Y + item.Bounds.Height <= viewport.Bounds.Height + 0.75,
            $"Item {at} + {item.Bounds.Size} outside {viewport.Bounds.Size}");
    }

    /// <summary>Filesystem and free-space labels, and volume name and utilization, have separate columns at both supported sizes.</summary>
    /// <param name="width">The window width.</param>
    /// <param name="height">The window height.</param>
    [AvaloniaTheory]
    [InlineData(1280, 720)]
    [InlineData(1440, 920)]
    public void VolumeRowLabelsDoNotOverlap(int width, int height)
    {
        var main = SampleApplication.Show();
        main.Overview.SectionIndex = 2;
        var window = new MainWindow { DataContext = main, Width = width, Height = height };
        window.Show();
        try
        {
            Draw();
            var rows = window.GetVisualDescendants().OfType<Grid>()
                .Where(row => row.DataContext is VolumeMeter && row.Children.OfType<Meter>().Any()).ToArray();
            Assert.NotEmpty(rows);
            foreach (var row in rows)
            {
                var labels = row.Children.OfType<TextBlock>().ToArray();
                Assert.Equal(4, labels.Length);
                foreach (var line in new[] { 0, 2 })
                {
                    var left = Assert.Single(labels, text => Grid.GetRow(text) == line && Grid.GetColumn(text) == 0);
                    var right = Assert.Single(labels, text => Grid.GetRow(text) == line && Grid.GetColumn(text) == 1);
                    Assert.True(left.Bounds.Right + 7 < right.Bounds.Left + 0.5, $"Overlapping labels: {left.Text} and {right.Text}");
                    Assert.False(string.IsNullOrEmpty(left.Text));
                    Assert.False(string.IsNullOrEmpty(right.Text));
                }
            }
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Commits the window's pending binding, selection and layout work.</summary>
    private static void Draw() => Dispatcher.UIThread.RunJobs();
}
