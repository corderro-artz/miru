using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;

namespace Vaporsoft.Miru;

/// <summary>Draws the Miru icon of the design system for places that need a bitmap: the taskbar and the tray.</summary>
internal static class AppIcon
{
    /// <summary>The name of the icon for this system in the design system.</summary>
    private static readonly string Kind = OperatingSystem.IsMacOS() ? "app/vaporsoft-mac" : OperatingSystem.IsLinux() ? "app/vaporsoft-lin" : "app/vaporsoft-win";

    /// <summary>Draws the icon for a window or the tray.</summary>
    /// <param name="size">The width and height in pixels.</param>
    /// <returns>The icon.</returns>
    public static WindowIcon Draw(int size)
    {
        using var bitmap = Render(size);
        return new WindowIcon(bitmap);
    }

    /// <summary>Draws the icon as a picture.</summary>
    /// <param name="size">The width and height in pixels.</param>
    /// <returns>The picture.</returns>
    public static Bitmap Render(int size)
    {
        var icon = new Icon { Kind = Kind, Size = size };
        icon.Measure(new Size(size, size));
        icon.Arrange(new Rect(0, 0, size, size));
        var bitmap = new RenderTargetBitmap(new PixelSize(size, size));
        bitmap.Render(icon);
        return bitmap;
    }
}
