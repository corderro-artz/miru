using Avalonia;
using Avalonia.Animation;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Vaporsoft.Miru.ViewModels;

namespace Vaporsoft.Miru.Views;

/// <summary>The three finite panes below the fixed overview statistics.</summary>
public sealed partial class OverviewView : AppPage
{
    /// <summary>The horizontal transition between sections.</summary>
    private static readonly PageSlide Slide = new(TimeSpan.FromMilliseconds(180), PageSlide.SlideAxis.Horizontal);
    /// <summary>The current physical wheel gesture.</summary>
    private readonly WheelSteps _wheel = new();
    /// <summary>The three retained content panes.</summary>
    private readonly Control[] _pages;
    /// <summary>Measured device and volume viewports.</summary>
    private readonly Grid _devices, _volumes;
    /// <summary>The respective finite inner page selectors.</summary>
    private readonly ItemNavigator _devicePager, _volumePager;
    /// <summary>The model currently attached to this view.</summary>
    private OverviewViewModel? _model;
    /// <summary>The list supplied by the shared page-dot template.</summary>
    private ListBox? _pips;
    /// <summary>Selected pane and explicitly requested transition direction.</summary>
    private int _shown = -1, _step;

    /// <summary>Tracks same-control pointer-to-keyboard takeover even when Avalonia has not reissued focus.</summary>
    private bool _keyboardMode;

    /// <summary>Loads the view.</summary>
    public OverviewView()
    {
        InitializeComponent();
        _pages = [(Control)Resources["InventoryPane"]!, (Control)Resources["LoadPane"]!, (Control)Resources["VolumesPane"]!];
        _devices = ((Grid)_pages[0]).Children.OfType<Grid>().Single();
        _volumes = ((Grid)_pages[2]).Children.OfType<Grid>().Single();
        _devicePager = ((Grid)_pages[0]).Children.OfType<DockPanel>().First().Children.OfType<ItemNavigator>().Single();
        _volumePager = ((Grid)_pages[2]).Children.OfType<DockPanel>().First().Children.OfType<ItemNavigator>().Single();
        _devices.SizeChanged += (_, _) => FitDevices();
        _volumes.SizeChanged += (_, _) => FitVolumes();
        Sections.SelectedIndexChanged += (_, _) => ShowSection();
        Sections.TemplateApplied += OnPipsTemplate;
        Deck.AddHandler(PointerWheelChangedEvent, OnDeckWheel, RoutingStrategies.Tunnel);
        Deck.AddHandler(PointerPressedEvent, (_, _) => _keyboardMode = false, RoutingStrategies.Tunnel, true);
        Deck.AddHandler(KeyDownEvent, (_, _) => _keyboardMode = true, RoutingStrategies.Tunnel, true);
        Deck.AddHandler(GotFocusEvent, (_, e) =>
        {
            if (e.NavigationMethod == NavigationMethod.Pointer)
            {
                _keyboardMode = false;
            }
            else if (e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional)
            {
                _keyboardMode = true;
            }
        }, RoutingStrategies.Bubble, true);
        Sections.AddHandler(KeyDownEvent, OnSectionKey, RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) => Observe();
        AttachedToVisualTree += (_, _) => Observe();
        DetachedFromVisualTree += (_, _) => DetachModel();
        ShowSection();
    }

    /// <summary>Subscribes to the current model while the view is attached.</summary>
    private void Observe()
    {
        if (!this.IsAttachedToVisualTree() || ReferenceEquals(DataContext, _model))
        {
            return;
        }
        DetachModel();
        if (DataContext is OverviewViewModel model)
        {
            _model = model;
            foreach (var page in _pages)
            {
                // Keep the inner selector bindings alive when a pane leaves the deck.
                page.DataContext = model;
            }

            model.DevicePages.Changing += OnDevicePagesChanging;
            model.VolumePages.Changing += OnVolumePagesChanging;
            foreach (var page in model.Components)
            {
                page.InventoryClearing += OnInventoryClearing;
            }

            FitDevices();
            FitVolumes();
        }
    }

    /// <summary>Releases model subscriptions when the view departs.</summary>
    private void DetachModel()
    {
        if (_model is not { } model) return;
        model.DevicePages.Changing -= OnDevicePagesChanging;
        model.VolumePages.Changing -= OnVolumePagesChanging;
        foreach (var page in model.Components)
        {
            page.InventoryClearing -= OnInventoryClearing;
        }

        _model = null;
    }

    // CardPanel uses these same widths and gaps; each card and volume row has
    // a bounded height. Count only whole rows within the actual allocated viewport.
    /// <summary>Measures how many complete cards fit in the current viewport.</summary>
    private void FitDevices()
    {
        if (_devices.Bounds is { Width: > 0, Height: > 0 } bounds)
        {
            // The shared CardPanel now rounds its trailing edge inward. Retain
            // only the measured bottom inset for its complete rows.
            _model?.DevicePages.Fit(Fit(bounds.Width, 248, 12) * Fit(bounds.Height - 2, 210, 12));
        }
    }

    /// <summary>Measures how many complete rows fit.</summary>
    private void FitVolumes()
    {
        if (_volumes.Bounds.Height > 0)
        {
            _model?.VolumePages.Fit(Fit(_volumes.Bounds.Height, 62, 8));
        }
    }

    /// <summary>Calculates only complete items in an allocated span.</summary>
    /// <param name="space">Allocated space.</param>
    /// <param name="item">Item size.</param>
    /// <param name="gap">Spacing.</param>
    /// <returns>The number of full items, at least one.</returns>
    private static int Fit(double space, double item, double gap) => Math.Max(1, (int)Math.Floor((space + gap) / (item + gap)));

    /// <summary>Names the dots created by the shared pager template.</summary>
    /// <param name="sender">The pager.</param>
    /// <param name="args">Its template parts.</param>
    private void OnPipsTemplate(object? sender, TemplateAppliedEventArgs args)
    {
        if (_pips is not null) _pips.ContainerPrepared -= NamePip;
        _pips = args.NameScope.Find<ListBox>("PART_PipsPagerList");
        if (_pips is null) return;
        _pips.ContainerPrepared += NamePip;
        for (var i = 0; i < OverviewViewModel.SectionNames.Count; i++)
        {
            if (_pips.ContainerFromIndex(i) is { } dot) NamePip(dot, i);
        }
    }

    /// <summary>Names a newly prepared page dot.</summary>
    /// <param name="sender">The list.</param>
    /// <param name="args">The new container.</param>
    private static void NamePip(object? sender, ContainerPreparedEventArgs args) => NamePip(args.Container, args.Index);

    /// <summary>Assigns the section name both visually as a tooltip and to accessibility.</summary>
    /// <param name="dot">The page-dot container.</param>
    /// <param name="index">The outer page.</param>
    private static void NamePip(Control dot, int index)
    {
        if (index >= 0 && index < OverviewViewModel.SectionNames.Count)
        {
            var name = OverviewViewModel.SectionNames[index];
            AutomationProperties.SetName(dot, name);
            ToolTip.SetTip(dot, name);
        }
    }

    /// <summary>Returns focus to a visible page dot.</summary>
    /// <param name="index">The outer page.</param>
    /// <param name="method">The original input modality.</param>
    private void FocusSection(int index, NavigationMethod method) => _pips?.ContainerFromIndex(index)?.Focus(method);

    /// <summary>Recovers focus before a selected device card leaves the viewport.</summary>
    /// <param name="rows">The next set of cards.</param>
    /// <param name="total">The next page count.</param>
    private void OnDevicePagesChanging(IReadOnlyList<HardwarePage> rows, int total)
    {
        if (_model is not { } model) return;
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Control focused && focused.GetSelfAndVisualAncestors().OfType<Control>().FirstOrDefault(c => c.DataContext is HardwarePage)?.DataContext is HardwarePage card)
        {
            // The container remains focused when its unchanged device stays in the same slot.
            if (model.DevicePages.Items.IndexOf(card) is var old && old >= 0 && (old >= rows.Count || !ReferenceEquals(rows[old], card)))
            {
                Recover(focused, _devicePager, total);
            }
        }

        if (total <= 1 && _devicePager.IsKeyboardFocusWithin)
        {
            RecoverPager(_devicePager);
        }
    }

    /// <summary>Moves keyboard focus before the focused device disappears from a card.</summary>
    /// <param name="sender">The changing hardware page.</param>
    /// <param name="e">The notification.</param>
    private void OnInventoryClearing(object? sender, EventArgs e)
    {
        var navigator = _devices.GetVisualDescendants().OfType<ItemNavigator>()
            .FirstOrDefault(item => ReferenceEquals(item.DataContext, sender) && item.IsKeyboardFocusWithin);
        if (navigator is not null && _model is { } model)
        {
            var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
            Recover(focused ?? navigator, _devicePager, model.DevicePages.PageCount);
        }
    }

    /// <summary>Recovers focus when volume paging is no longer needed.</summary>
    /// <param name="rows">The next visible volume rows.</param>
    /// <param name="total">The next page count.</param>
    private void OnVolumePagesChanging(IReadOnlyList<VolumeMeter> rows, int total)
    {
        if (total <= 1 && _volumePager.IsKeyboardFocusWithin)
        {
            RecoverPager(_volumePager);
        }
    }

    /// <summary>Keeps focus on an available navigator or outer dot.</summary>
    /// <param name="focused">The departing focused element.</param>
    /// <param name="pager">The finite pager.</param>
    /// <param name="total">The next page count.</param>
    private void Recover(Control focused, ItemNavigator pager, int total)
    {
        var method = _keyboardMode || focused.Classes.Contains(":focus-visible") ? NavigationMethod.Directional : NavigationMethod.Unspecified;
        if (total > 1 && pager.IsEffectivelyVisible)
        {
            pager.Focus(method);
        }
        else
        {
            FocusSection(Sections.SelectedPageIndex, method);
        }
    }

    /// <summary>Keeps focus when an inner pager disappears.</summary>
    /// <param name="pager">The departing inner pager.</param>
    private void RecoverPager(ItemNavigator pager)
    {
        var focus = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
        Recover(focus ?? pager, pager, 0);
    }

    /// <summary>Switches actual content: inactive panes cannot receive focus.</summary>
    private void ShowSection()
    {
        var next = Sections.SelectedPageIndex;
        if (next < 0 || next >= _pages.Length || next == _shown) return;
        Pane.IsTransitionReversed = _step == 0 ? next < _shown : _step < 0;
        Pane.PageTransition = _shown < 0 || Motion.IsReduced ? null : Slide;
        if (Pane.IsKeyboardFocusWithin || Sections.IsKeyboardFocusWithin)
        {
            var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
            var method = _keyboardMode || focused?.Classes.Contains(":focus-visible") == true ? NavigationMethod.Directional : NavigationMethod.Unspecified;
            FocusSection(next, method);
        }

        _shown = next;
        Pane.Content = _pages[next];
    }

    /// <summary>Cycles the three outer sections.</summary>
    /// <param name="direction">Positive for next, negative for previous.</param>
    private void Step(int direction)
    {
        _step = direction;
        Sections.SetCurrentValue(PipsPager.SelectedPageIndexProperty, (_shown + direction + _pages.Length) % _pages.Length);
        _step = 0;
    }

    /// <summary>Consumes wheel input without any vertical center scrolling.</summary>
    /// <param name="sender">The content deck.</param>
    /// <param name="e">The wheel input.</param>
    private void OnDeckWheel(object? sender, PointerWheelEventArgs e)
    {
        var delta = Math.Abs(e.Delta.X) > Math.Abs(e.Delta.Y) ? e.Delta.X : e.Delta.Y;
        if (delta == 0) return;
        e.Handled = true;
        if (e.KeyModifiers != KeyModifiers.None) return;
        var direction = _wheel.Step(delta, e.Timestamp);
        if (direction != 0) Step(direction);
    }

    /// <summary>Retains cyclic keyboard movement on the page-dot selector.</summary>
    /// <param name="sender">The page-dot selector.</param>
    /// <param name="e">The keyboard input.</param>
    private void OnSectionKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None) return;
        if (e.Key is Key.Right or Key.PageDown or Key.Left or Key.PageUp)
        {
            Step(e.Key is Key.Right or Key.PageDown ? 1 : -1);
        }
        else if (e.Key is Key.Home or Key.End)
        {
            Sections.SetCurrentValue(PipsPager.SelectedPageIndexProperty, e.Key == Key.Home ? 0 : _pages.Length - 1);
        }
        else
        {
            return;
        }

        FocusSection(Sections.SelectedPageIndex, NavigationMethod.Directional);
        e.Handled = true;
    }
}
