using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks the tray, its windows and the theme.</summary>
public sealed class ShellTests
{
    /// <summary>The view model.</summary>
    private readonly MainViewModel _main = SampleApplication.Show();

    /// <summary>The desktop session.</summary>
    private readonly ClassicDesktopStyleApplicationLifetime _desktop = new() { ShutdownMode = ShutdownMode.OnExplicitShutdown };

    /// <summary>The notifications that were sent.</summary>
    private readonly List<(string Title, string Message)> _notifications = [];

    /// <summary>The running application.</summary>
    private static Application Application => Application.Current!;

    /// <summary>The icon in the tray.</summary>
    private static TrayIcon Tray => TrayIcon.GetIcons(Application)!.Single();

    /// <summary>Closing the window hides it, and the tray brings it back.</summary>
    [AvaloniaFact]
    public void ClosingHidesTheWindow()
    {
        var window = Start();
        window.Close();
        Assert.False(window.IsVisible);
        Assert.False(_main.Reader.IsWindowOpen);

        Choose("Settings");
        Assert.True(window.IsVisible);
        Assert.True(_main.Reader.IsWindowOpen);
        Assert.Same(_main.SettingsPages, _main.Page);
    }

    /// <summary>The quick view and the pinned readings open once, and can be opened again after closing.</summary>
    /// <param name="command">The command in the tray.</param>
    /// <param name="type">The window that it opens.</param>
    [AvaloniaTheory]
    [InlineData("Quick view", typeof(QuickViewWindow))]
    [InlineData("Pin readings", typeof(PinnedWindow))]
    public void SmallWindowsOpenOnce(string command, Type type)
    {
        var opened = new List<Window>();
        using var subscription = Window.WindowOpenedEvent.AddClassHandler(type, (sender, _) => opened.Add((Window)sender!));
        Start();

        Choose(command);
        Choose(command);
        Assert.Single(opened);

        opened[0].Close();
        Choose(command);
        Assert.Equal(2, opened.Count);
        opened[1].Close();
    }

    /// <summary>The tray pauses reading and then offers to continue.</summary>
    [AvaloniaFact]
    public void TrayPausesReading()
    {
        Start();
        Choose("Pause reading");
        Assert.True(_main.Live.IsPaused);
        Choose("Continue reading");
        Assert.False(_main.Live.IsPaused);
    }

    /// <summary>The theme follows the setting.</summary>
    [AvaloniaFact]
    public void ThemeFollowsTheSetting()
    {
        Start();
        _main.Settings.Theme.Selected = "Dark";
        Assert.Equal(ThemeVariant.Dark, Application.RequestedThemeVariant);
        _main.Settings.Theme.Reset();
        Assert.Equal(ThemeVariant.Default, Application.RequestedThemeVariant);
    }

    /// <summary>After sign-in, Miru starts in the tray. The window opens when the user asks for it.</summary>
    [AvaloniaFact]
    public void StartsInTheTray()
    {
        var shell = new Shell(Application, _desktop, _main, (_, _) => { });
        shell.Start(inTray: true);
        Assert.Null(_desktop.MainWindow);
        Assert.False(_main.Reader.IsWindowOpen);

        shell.ShowWindow();
        Assert.True(_main.Reader.IsWindowOpen);
        Choose("Quit");
    }

    /// <summary>An alert is a notification while the window is closed, and only an alert while the user looks at Miru.</summary>
    [AvaloniaFact]
    public void AlertsBecomeNotifications()
    {
        var window = Start();
        window.Activate();
        Dispatcher.UIThread.RunJobs();
        ShowVolumes(("D", 1));
        Assert.Empty(_notifications);

        window.Close();
        ShowVolumes(("F", 1));
        Assert.Equal(("F: is 99% full", "1 GB of 100 GB is free."), Assert.Single(_notifications));

        ShowVolumes(("G", 1), ("H", 2));
        Assert.Equal(("2 alerts", "G: is 99% full\nH: is 98% full"), _notifications[1]);
    }

    /// <summary>Without notifications, alerts are only listed.</summary>
    [AvaloniaFact]
    public void NotificationsCanBeTurnedOff()
    {
        Start().Close();
        _main.Settings.AlertDelivery.Selected = "Only in Miru";
        var count = _main.Alerts.Count;
        ShowVolumes(("F", 1));
        Assert.Equal(count + 1, _main.Alerts.Count);
        Assert.Empty(_notifications);
    }

    /// <summary>Chooses a command from the menu of the tray.</summary>
    /// <param name="header">The text of the command.</param>
    private static void Choose(string header) =>
        Tray.Menu!.OfType<NativeMenuItem>().Single(item => item.Header == header).Command!.Execute(null);

    /// <summary>Shows volumes of 100 GB.</summary>
    /// <param name="volumes">Their letters, and their free space in gigabytes.</param>
    private void ShowVolumes(params (string Letter, ulong Free)[] volumes) => _main.Show(new()
    {
        Volumes = SampleComputer.Ok("Win32_Volume", volumes.Select(volume => SampleComputer.Volume(volume.Letter, "Data", 100, volume.Free, "NTFS")).ToArray()),
    });

    /// <summary>Starts the shell and shows its window, as the desktop session does.</summary>
    /// <returns>The main window.</returns>
    private Window Start()
    {
        new Shell(Application, _desktop, _main, (title, message) => _notifications.Add((title, message))).Start(inTray: false);
        _desktop.MainWindow!.Show();
        return _desktop.MainWindow;
    }
}
