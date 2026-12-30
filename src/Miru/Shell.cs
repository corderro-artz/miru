using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru;

/// <summary>Opens the windows, and keeps Miru in the tray.</summary>
/// <param name="application">The application.</param>
/// <param name="desktop">The desktop session.</param>
/// <param name="main">The view model that all windows share.</param>
/// <param name="notify">Shows a notification with a title and a message.</param>
internal sealed class Shell(Application application, IClassicDesktopStyleApplicationLifetime desktop, MainViewModel main, Action<string, string> notify)
{
    /// <summary>How often Miru checks whether it is time for a snapshot.</summary>
    private static readonly TimeSpan SnapshotCheck = TimeSpan.FromMinutes(1);

    /// <summary>The main window. Closing it can hide it.</summary>
    private MainWindow? _window;

    /// <summary>The quick view, while it is open.</summary>
    private Window? _quickView;

    /// <summary>The pinned readings, while they are open.</summary>
    private Window? _pinned;

    /// <summary>Whether the user asked Miru to quit, so closing the window no longer hides it.</summary>
    private bool _isQuitting;

    /// <summary>Applies the theme, prepares the windows, adds the tray icon and starts to read.</summary>
    /// <param name="inTray">Whether the main window stays closed until the user asks for it.</param>
    public void Start(bool inTray)
    {
        ApplyTheme();
        main.Settings.Theme.PropertyChanged += (_, _) => ApplyTheme();

        _window = new MainWindow { DataContext = main, Icon = AppIcon.Draw(64) };
        _window.FitInitialWindow();
        _window.Closing += (_, e) => OnClosing(e);
        _window.PropertyChanged += (_, e) =>
        {
            if (e.Property == Visual.IsVisibleProperty)
            {
                main.Reader.IsWindowOpen = _window.IsVisible;
            }
        };
        if (inTray)
        {
            main.Reader.IsWindowOpen = false;
        }
        else
        {
            // The desktop session shows this window.
            desktop.MainWindow = _window;
        }

        TrayIcon.SetIcons(application, [CreateTrayIcon()]);
        main.Noticed += (_, alerts) => Notify(alerts);
        main.Reader.Start();
        DispatcherTimer.Run(CheckSnapshot, SnapshotCheck);
    }

    /// <summary>Shows the main window in front.</summary>
    public void ShowWindow()
    {
        _window!.Show();
        if (_window.WindowState == WindowState.Minimized)
        {
            _window.WindowState = WindowState.Normal;
        }

        _window.Activate();
    }

    /// <summary>Shows alerts as one notification, unless the user is looking at Miru.</summary>
    /// <param name="alerts">The alerts.</param>
    private void Notify(IReadOnlyList<AlertEntry> alerts)
    {
        if (main.Settings.AlertDelivery.Selected == "As notifications" && _window is not { IsVisible: true, IsActive: true })
        {
            var (title, message) = alerts is [var only] ? (only.Title, only.Detail) : ($"{alerts.Count} alerts", string.Join('\n', alerts.Select(alert => alert.Title)));
            notify(title, message);
        }
    }

    /// <summary>Saves a snapshot if it is time for one.</summary>
    /// <returns>Always true, to check again.</returns>
    private bool CheckSnapshot()
    {
        _ = main.SaveSnapshotAsync(DateTimeOffset.Now);
        return true;
    }

    /// <summary>Follows the setting, or the system.</summary>
    private void ApplyTheme() => application.RequestedThemeVariant = main.Settings.Theme.Selected switch
    {
        "Light" => ThemeVariant.Light,
        "Dark" => ThemeVariant.Dark,
        _ => ThemeVariant.Default,
    };

    /// <summary>Hides the window instead when Miru runs in the tray, and quits otherwise.</summary>
    /// <param name="e">The request to close.</param>
    private void OnClosing(WindowClosingEventArgs e)
    {
        if (_isQuitting || e.CloseReason is WindowCloseReason.OSShutdown or WindowCloseReason.ApplicationShutdown)
        {
            return;
        }

        e.Cancel = true;
        if (main.Settings.RunInTray.IsOn)
        {
            _window!.Hide();
        }
        else
        {
            Quit();
        }
    }

    /// <summary>Creates the tray icon and its menu.</summary>
    /// <returns>The tray icon.</returns>
    private TrayIcon CreateTrayIcon()
    {
        var pause = new NativeMenuItem("Pause reading");
        pause.Command = new RelayCommand(() =>
        {
            main.Live.IsPaused = !main.Live.IsPaused;
            pause.Header = main.Live.IsPaused ? "Continue reading" : "Pause reading";
        });

        return new TrayIcon
        {
            Icon = AppIcon.Draw(32),
            ToolTipText = "Miru",
            Command = new RelayCommand(ShowQuickView),
            Menu =
            [
                new NativeMenuItem("Open Miru") { Command = new RelayCommand(ShowWindow) },
                new NativeMenuItem("Quick view") { Command = new RelayCommand(ShowQuickView) },
                new NativeMenuItem("Pin readings") { Command = new RelayCommand(ShowPinned) },
                new NativeMenuItemSeparator(),
                pause,
                new NativeMenuItem("Settings") { Command = new RelayCommand(ShowSettings) },
                new NativeMenuItemSeparator(),
                new NativeMenuItem("Quit") { Command = new RelayCommand(Quit) },
            ],
        };
    }

    /// <summary>Shows the settings.</summary>
    private void ShowSettings()
    {
        main.ShowSettingsCommand.Execute(null);
        ShowWindow();
    }

    /// <summary>Shows the quick view above the tray.</summary>
    private void ShowQuickView()
    {
        if (_quickView is null)
        {
            _quickView = new QuickViewWindow(new RelayCommand(ShowWindow)) { DataContext = main };
            _quickView.Closed += (_, _) => _quickView = null;
            _quickView.Show();
        }

        _quickView.Activate();
    }

    /// <summary>Keeps the processor and memory on top of other windows.</summary>
    private void ShowPinned()
    {
        if (_pinned is null)
        {
            _pinned = new PinnedWindow { DataContext = main };
            _pinned.Closed += (_, _) => _pinned = null;
            _pinned.Show();
        }

        _pinned.Activate();
    }

    /// <summary>Closes every window and ends Miru.</summary>
    private void Quit()
    {
        _isQuitting = true;
        desktop.Shutdown();
    }
}
