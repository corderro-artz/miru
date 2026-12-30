using Avalonia;
using Avalonia.Controls;
using Avalonia.Labs.Notifications;
using Avalonia.Threading;
using Vaporsoft.Miru.Reading;

namespace Vaporsoft.Miru;

/// <summary>Starts Miru.</summary>
internal static class Program
{
    /// <summary>
    /// Runs the application until it is asked to quit. Closing the window can leave it in the tray. If Miru already runs, its
    /// window opens instead.
    /// </summary>
    /// <param name="args">The command line.</param>
    /// <returns>Zero for a normal exit; the native smoke check returns nonzero if startup fails.</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        if (Collectors.TryRunHelper())
        {
            return 0;
        }

        if (args.Contains("--temporary-profile") || args.Contains("--verify-startup"))
        {
            // No singleton handoff or system notification registration in an isolated native test.
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
        }

        using var instance = new RunningInstance(RunningInstance.StandardName);
        if (instance.IsFirst)
        {
            return BuildAvaloniaApp()
                .WithAppNotifications(Notifications.Options)
                .AfterSetup(builder => _ = instance.ListenAsync(() => Dispatcher.UIThread.Post(((App)builder.Instance!).ShowWindow)))
                .StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
        }
        else if (!args.Contains(SignInEntry.TrayArgument))
        {
            instance.ShowFirst();
        }

        return 0;
    }

    /// <summary>Sets up Avalonia. The XAML previewer calls this too.</summary>
    /// <returns>The builder.</returns>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect();
}
