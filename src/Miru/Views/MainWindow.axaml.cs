using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Styling;
using Vaporsoft.Miru.ViewModels;

namespace Vaporsoft.Miru.Views;

/// <summary>The main window with the platform frame and the current app theme.</summary>
public sealed partial class MainWindow : AppWindow
{
    /// <summary>Loads the window.</summary>
    public MainWindow() => InitializeComponent();

    /// <summary>Fits the default initial size to a reliably reported screen without violating the minimum.</summary>
    internal void FitInitialWindow()
    {
        var screens = Screens;
        var size = InitialSizeFromScreens(
            new(Width, Height), new(MinWidth, MinHeight), Geometry(screens.Primary),
            screens.All.Select(screen => (screen.WorkingArea.Size, screen.Scaling)).ToArray(),
            () => Geometry(screens.ScreenFromWindow(this)));
        (Width, Height) = (size.Width, size.Height);

        static (PixelSize Area, double Scale)? Geometry(Screen? screen) => screen is null
            ? null : (screen.WorkingArea.Size, screen.Scaling);
    }

    /// <summary>Chooses the primary or a reliably known available screen, including a lone output with no primary designation.</summary>
    /// <param name="desired">The normal initial client size.</param>
    /// <param name="minimum">The mandated minimum.</param>
    /// <param name="primary">Reported primary work area and scaling, if any.</param>
    /// <param name="available">Work areas and scaling for connected screens.</param>
    /// <param name="fromWindow">The framework's screen enclosing the initial window, if needed.</param>
    /// <returns>The fitted size, or the normal initial size if no valid screen is known.</returns>
    internal static Size InitialSizeFromScreens(
        Size desired, Size minimum,
        (PixelSize Area, double Scale)? primary,
        IReadOnlyList<(PixelSize Area, double Scale)> available,
        Func<(PixelSize Area, double Scale)?> fromWindow)
    {
        // X11 can report a perfectly usable output without marking any screen
        // primary. Do not skip its work area or guess between multiple outputs.
        var screen = Usable(primary) ? primary : available.Count switch
        {
            1 => available[0],
            > 1 => fromWindow(),
            _ => null,
        };
        return Usable(screen) && screen is { } geometry
            ? InitialSize(desired, minimum, geometry.Area, geometry.Scale) : desired;

        static bool Usable((PixelSize Area, double Scale)? screen) => screen is { } geometry
            && geometry.Area.Width > 0 && geometry.Area.Height > 0 && double.IsFinite(geometry.Scale) && geometry.Scale > 0;
    }

    /// <summary>Clamps the desired first-launch size to reported physical working-area dimensions in DIPs.</summary>
    /// <param name="desired">The normal initial client size.</param>
    /// <param name="minimum">The mandated minimum client size.</param>
    /// <param name="workArea">The reported working area in physical pixels.</param>
    /// <param name="scale">Physical pixels per DIP.</param>
    /// <returns>The initial size, respecting both minimum and available work area where compatible.</returns>
    internal static Size InitialSize(Size desired, Size minimum, PixelSize workArea, double scale)
    {
        if (!double.IsFinite(scale) || scale <= 0 || workArea.Width <= 0 || workArea.Height <= 0)
        {
            return desired;
        }

        return new(
            Math.Clamp(desired.Width, minimum.Width, Math.Max(minimum.Width, Math.Floor(workArea.Width / scale))),
            Math.Clamp(desired.Height, minimum.Height, Math.Max(minimum.Height, Math.Floor(workArea.Height / scale))));
    }

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);

        // The window of the design system does not offer these two keys, but its frame has them.
        if (e.NameScope.Find("PART_Frame") is VsWindowFrame frame)
        {
            (frame.ShowPin, frame.ShowGrip) = (true, true);
        }
    }

    /// <summary>Changes between light and dark. The setting follows.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private void OnThemeClick(object? sender, RoutedEventArgs e) =>
        ((MainViewModel)DataContext!).Settings.Theme.Selected = ActualThemeVariant == ThemeVariant.Dark ? "Light" : "Dark";
}
