using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vaporsoft.Miru.ViewModels;

namespace Vaporsoft.Miru.Views;

/// <summary>All hardware.</summary>
public sealed partial class HardwareView : UserControl
{
    /// <summary>The model currently attached to the page.</summary>
    private HardwareViewModel? _model;

    /// <summary>Tracks keyboard modality through pointer-to-keyboard takeover on the same control.</summary>
    private bool _keyboardMode;

    /// <summary>Loads the view.</summary>
    public HardwareView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Observe();
        AttachedToVisualTree += (_, _) => Observe();
        DetachedFromVisualTree += (_, _) => DetachModel();
        AddHandler(PointerPressedEvent, (_, _) => _keyboardMode = false, RoutingStrategies.Tunnel, true);
        AddHandler(KeyDownEvent, (_, _) => _keyboardMode = true, RoutingStrategies.Tunnel, true);
        AddHandler(GotFocusEvent, (_, e) =>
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
    }

    /// <summary>Only an actual user action from the shared navigator can select another device.</summary>
    /// <param name="sender">The navigator that the user operated.</param>
    /// <param name="args">The accepted zero-based selection.</param>
    private void OnDeviceSelectionInvoked(object? sender, ItemNavigationEventArgs args)
    {
        if (sender is ItemNavigator { DataContext: HardwarePage page } && ReferenceEquals(_model?.Nav.Current, page))
        {
            page.SelectedIndex = args.SelectedIndex;
        }
    }

    /// <summary>Reconciles the model-owned selection after a recycled detail template changes context.</summary>
    /// <param name="sender">The recycled navigator.</param>
    /// <param name="args">The context-change notification.</param>
    private void OnDeviceNavigatorContextChanged(object? sender, EventArgs args)
    {
        if (sender is ItemNavigator { DataContext: HardwarePage page } navigator)
        {
            // Count and index can rebind in either order. The view may briefly
            // normalize against the old count; never feed that coercion to the model.
            Dispatcher.UIThread.Post(() =>
            {
                if (ReferenceEquals(navigator.DataContext, page) && ReferenceEquals(_model?.Nav.Current, page))
                {
                    navigator.SetCurrentValue(ItemNavigator.SelectedIndexProperty, page.SelectedIndex);
                }
            }, DispatcherPriority.Render);
        }
    }

    /// <summary>Subscribes to the current hardware model only while this view is attached.</summary>
    private void Observe()
    {
        if (!this.IsAttachedToVisualTree() || ReferenceEquals(DataContext, _model))
        {
            return;
        }

        DetachModel();
        if (DataContext is HardwareViewModel model)
        {
            _model = model;
            foreach (var page in model.Pages)
            {
                page.InventoryClearing += OnInventoryClearing;
            }
        }
    }

    /// <summary>Releases the outgoing page subscriptions.</summary>
    private void DetachModel()
    {
        if (_model is not { } model)
        {
            return;
        }

        foreach (var page in model.Pages)
        {
            page.InventoryClearing -= OnInventoryClearing;
        }

        _model = null;
    }

    /// <summary>When a live device disappears while its navigator has focus, returns to the category or its search field.</summary>
    /// <param name="sender">The hardware page that will lose its inventory.</param>
    /// <param name="e">The notification.</param>
    private void OnInventoryClearing(object? sender, EventArgs e)
    {
        var navigator = this.GetVisualDescendants().OfType<ItemNavigator>()
            .FirstOrDefault(item => ReferenceEquals(item.DataContext, sender) && item.IsKeyboardFocusWithin);
        if (navigator is null)
        {
            return;
        }

        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
        var method = _keyboardMode || focused?.Classes.Contains(":focus-visible") == true ? NavigationMethod.Directional : NavigationMethod.Unspecified;
        var sidebar = this.GetVisualDescendants().OfType<Sidebar>().Single();
        if (sidebar.ContainerFromItem(sender!) is not Control container || !container.Focus(method))
        {
            this.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(field => field.IsEffectivelyVisible)?.Focus(method);
        }
    }
}
