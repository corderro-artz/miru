using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Labs.Notifications;
using Avalonia.Threading;

namespace Vaporsoft.Miru;

/// <summary>Shows notifications of the system. On macOS they need Miru to be an application bundle.</summary>
internal static class Notifications
{
    /// <summary>The names of Miru for the system. The notifications leave with Miru, because it does not keep its alerts.</summary>
    public static AppNotificationOptions Options { get; } = new()
    {
        AppName = "Miru",
        AppUserModelId = "Vaporsoft.Miru",
        AppId = "dev.vaporsoft.miru",
        ClearOnAppClose = true,
    };

    /// <summary>Shows a notification.</summary>
    /// <param name="title">What happened.</param>
    /// <param name="message">What it means.</param>
    public static void Show(string title, string message)
    {
        if (NativeNotificationManager.Current?.CreateNotification(null) is not { } notification)
        {
            return;
        }

        try
        {
            using var icon = AppIcon.Render(64);
            (notification.Title, notification.Message, notification.Icon) = (title, message, icon);
            notification.Show();
        }
        catch (COMException)
        {
            // Windows has turned notifications off. The alert is still under the bell.
        }
    }

    /// <summary>Calls back when the user clicks a notification.</summary>
    /// <param name="open">Opens Miru.</param>
    public static void OnClick(Action open)
    {
        if (NativeNotificationManager.Current is { } manager)
        {
            manager.NotificationCompleted += (_, e) =>
            {
                if (e.IsActivated)
                {
                    Dispatcher.UIThread.Post(open);
                }
            };
        }
    }
}
