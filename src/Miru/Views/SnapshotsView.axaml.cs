using Avalonia.Interactivity;
using Vaporsoft.Miru.ViewModels;

namespace Vaporsoft.Miru.Views;

/// <summary>What changed between two saved snapshots.</summary>
public sealed partial class SnapshotsView : AppPage
{
    /// <summary>Loads the view.</summary>
    public SnapshotsView() => InitializeComponent();

    /// <summary>Saves a snapshot, and tells how that went.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private async void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not SnapshotsViewModel page)
        {
            return;
        }

        IsEnabled = false;
        try
        {
            await page.SaveAsync();
        }
        finally
        {
            IsEnabled = true;
        }
    }
}
