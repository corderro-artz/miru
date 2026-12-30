using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Vaporsoft.Miru.Tests;

/// <summary>Finds text and glyphs that do not fit. It follows the clipping check of the design system.</summary>
internal static class CutOff
{
    /// <summary>Finds everything in a window that is cut off by accident.</summary>
    /// <param name="window">The window, already drawn.</param>
    /// <returns>A description of each.</returns>
    public static IReadOnlyList<string> Find(Window window) =>
    [
        .. window.GetVisualDescendants()
            .Where(visual => visual.IsEffectivelyVisible && visual.Bounds.Width > 0)
            .Select(visual => Check(visual, window))
            .OfType<string>()
            .Distinct(),
    ];

    /// <summary>Checks one text or shape.</summary>
    /// <param name="visual">The text or shape.</param>
    /// <param name="window">The window.</param>
    /// <returns>What is wrong, or null.</returns>
    private static string? Check(Visual visual, Window window)
    {
        switch (visual)
        {
            case TextBlock { Text.Length: > 0 } text:
                var needed = text.DesiredSize.Width - text.Margin.Left - text.Margin.Right;
                if (text.TextTrimming == TextTrimming.None && text.TextWrapping == TextWrapping.NoWrap && needed > text.Bounds.Width + 0.5)
                {
                    return $"{Describe(text)} needs {needed:0.#} pixels and has {text.Bounds.Width:0.#}";
                }

                var layout = text.TextLayout;
                var bottom = layout.Height + layout.OverhangAfter;
                return Compare(text, new Rect(new Point(layout.OverhangLeading, bottom - layout.Extent), new Point(layout.Width - layout.OverhangTrailing, bottom)), window);

            case Shape { RenderedGeometry: { } geometry } shape:
                return Compare(shape, geometry.GetRenderBounds(new Pen(Brushes.Black, shape.Stroke is null ? 0 : shape.StrokeThickness)), window);

            default:
                return null;
        }
    }

    /// <summary>Compares what is painted with every parent that clips.</summary>
    /// <param name="visual">The text or shape.</param>
    /// <param name="paint">What it paints.</param>
    /// <param name="window">The window.</param>
    /// <returns>What is wrong, or null.</returns>
    private static string? Compare(Visual visual, Rect paint, Window window)
    {
        paint = InWindow(visual, paint, window);
        foreach (var parent in visual.GetVisualAncestors().Where(parent => parent.ClipToBounds))
        {
            var clip = InWindow(parent, new Rect(parent.Bounds.Size), window);
            if (!clip.Intersects(paint))
            {
                return null;
            }

            if (parent is ScrollContentPresenter scroll && (scroll.Extent.Width > scroll.Viewport.Width + 0.5 || scroll.Extent.Height > scroll.Viewport.Height + 0.5))
            {
                // The user can scroll to the rest, so only what is inside counts from here on.
                paint = paint.Intersect(clip);
                continue;
            }

            var cut = Math.Max(Math.Max(clip.Left - paint.Left, paint.Right - clip.Right), Math.Max(clip.Top - paint.Top, paint.Bottom - clip.Bottom));
            // Text has a soft edge of up to one pixel.
            if (cut > (visual is TextBlock ? 1 : 0.5))
            {
                return $"{Describe(visual)} is cut by {cut:0.#} pixels in {Describe(parent)}";
            }
        }

        return null;
    }

    /// <summary>Converts an area to the coordinates of the window.</summary>
    /// <param name="visual">The control that the area belongs to.</param>
    /// <param name="area">The area.</param>
    /// <param name="window">The window.</param>
    /// <returns>The area in the window.</returns>
    private static Rect InWindow(Visual visual, Rect area, Window window) =>
        visual.TransformToVisual(window) is { } matrix ? area.TransformToAABB(matrix) : area;

    /// <summary>Names a control so that a person can find it.</summary>
    /// <param name="visual">The control.</param>
    /// <returns>Its type, classes and text, after its nearest parents.</returns>
    private static string Describe(Visual visual) => string.Join(" > ", visual.GetSelfAndVisualAncestors().Take(4).Reverse().Select(part =>
        part.GetType().Name
        + string.Concat(((StyledElement)part).Classes.Where(name => name[0] != ':').Select(name => $".{name}"))
        + (part is TextBlock { Text.Length: > 0 } text ? $" \"{text.Text}\"" : string.Empty)));
}
