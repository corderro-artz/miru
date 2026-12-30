using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace Vaporsoft.Miru.Views;

/// <summary>The most important values at a glance, above the tray.</summary>
public sealed partial class QuickViewWindow : Window
{
    /// <summary>The automatic tray position. Once dragged, the window stays where it was put.</summary>
    private PixelPoint? _trayPosition;

    /// <summary>Loads the window for the previewer.</summary>
    public QuickViewWindow() => InitializeComponent();

    /// <summary>Loads the window.</summary>
    /// <param name="open">Opens the main window.</param>
    public QuickViewWindow(ICommand open)
        : this() => OpenButton.Command = open;

    /// <inheritdoc />
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        PlaceAtTray(Bounds.Size);
    }

    /// <summary>Keeps room for the main action when mounted volumes change an open tool.</summary>
    /// <param name="sender">The volume viewport.</param>
    /// <param name="e">Its new and prior extents.</param>
    private void OnVolumeViewportChanged(object? sender, SizeChangedEventArgs e)
    {
        var delta = e.NewSize.Height - e.PreviousSize.Height;
        if (_trayPosition is null || !e.HeightChanged || delta == 0)
        {
            return;
        }

        var size = new Size(Bounds.Width, Bounds.Height + delta);
        SizeToContent = SizeToContent.Manual;
        Height = size.Height;
        if (_trayPosition == Position)
        {
            PlaceAtTray(size);
        }
    }

    /// <summary>Places the compact window inside the working area.</summary>
    /// <param name="content">The size of the complete tool.</param>
    private void PlaceAtTray(Size content)
    {
        if (Screens.Primary is not { } screen)
        {
            return;
        }

        var size = PixelSize.FromSize(content, screen.Scaling);
        var gap = (int)(16 * screen.Scaling);
        var area = screen.WorkingArea;
        _trayPosition = new PixelPoint(Math.Max(area.X, area.Right - size.Width - gap), Math.Max(area.Y, area.Bottom - size.Height - gap));
        Position = _trayPosition.Value;
    }
}
