using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace Vaporsoft.Miru.Views;

/// <summary>The running processes.</summary>
public sealed partial class ProcessesView : AppPage
{
    /// <summary>Loads the view.</summary>
    public ProcessesView() => InitializeComponent();

    /// <summary>Copies a value of a process.</summary>
    /// <param name="sender">The line of the menu, with the value.</param>
    /// <param name="e">The click.</param>
    private async void OnCopyClick(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard && ((MenuItem)sender!).CommandParameter is { } value)
        {
            await clipboard.SetTextAsync($"{value}");
            Toast.Show(this, "Copied", $"{value}");
        }
    }
}
