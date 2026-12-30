using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Vaporsoft.Miru.Reading;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru;

/// <summary>The application: the design system in <c>App.axaml</c>, and the shell that opens the windows.</summary>
public sealed partial class App : Application
{
    /// <summary>The shell, once Miru runs.</summary>
    private Shell? _shell;

    /// <summary>Shows the main window in front.</summary>
    public void ShowWindow() => _shell?.ShowWindow();

    /// <summary>Creates an isolated review session. Only explicit manual saves may write the selected review folder.</summary>
    /// <param name="args">Review launcher arguments.</param>
    /// <param name="create">The collector.</param>
    /// <returns>A model with no settings file, sign-in entry, scheduled writes, or normal snapshot library.</returns>
    internal static MainViewModel CreateReview(string[] args, Func<MachineSnapshotOptions, IMachineSnapshotCollector> create)
    {
        var index = Array.IndexOf(args, "--review-snapshots");
        var folder = !args.Contains("--verify-startup") && args.Contains("--temporary-profile")
            && index >= 0 && index + 1 < args.Length && Path.IsPathFullyQualified(args[index + 1]) ? args[index + 1] : null;
        var main = new MainViewModel(create, snapshots: folder, allowScheduledSnapshots: false);
        main.Settings.SaveSnapshots.Selected = "Never";
        main.Settings.KeepSnapshots.Selected = "Always";
        return main;
    }

    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var verify = desktop.Args?.Contains("--verify-startup") == true;
            var temporary = verify || desktop.Args?.Contains("--temporary-profile") == true;
            var main = temporary ? CreateReview(desktop.Args ?? [], Collectors.Create)
                : new MainViewModel(Collectors.Create, SettingsFile.Open(desktop.Args?.Contains("--import-akira-settings") == true), SnapshotFolder.StandardPath, new(SignInEntry.StandardPlace));
            _shell = new Shell(this, desktop, main, temporary ? (_, _) => { } : Notifications.Show);
            _shell.Start(inTray: desktop.Args?.Contains(SignInEntry.TrayArgument) == true);
            if (!temporary)
            {
                Notifications.OnClick(ShowWindow);
            }
            else if (verify && desktop.MainWindow is { } window)
            {
                // The same native window and collector as a normal launch, without reading or changing user settings.
                window.Opened += (_, _) => window.RequestAnimationFrame(_ =>
                    desktop.Shutdown(window is { IsVisible: true, Bounds.Width: > 0, Bounds.Height: > 0 } ? 0 : 2));
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
