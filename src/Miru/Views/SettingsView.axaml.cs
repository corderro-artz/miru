using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Views;

/// <summary>The settings.</summary>
public sealed partial class SettingsView : UserControl
{
    /// <summary>Loads the view.</summary>
    public SettingsView() => InitializeComponent();

    /// <summary>Opens a folder in the file manager. Before the first snapshot, the folder is empty.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private async void OnOpenFolderClick(object? sender, RoutedEventArgs e)
    {
        var folder = new DirectoryInfo(((FolderSetting)((Button)sender!).DataContext!).Path);
        try
        {
            folder.Create();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Toast.Show(this, "The folder could not be opened", exception.Message, StatusKind.Danger);
            return;
        }

        await TopLevel.GetTopLevel(this)!.Launcher.LaunchDirectoryInfoAsync(folder);
    }

    /// <summary>Lets the user choose another folder.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private async void OnChooseFolderClick(object? sender, RoutedEventArgs e)
    {
        var setting = (FolderSetting)((Button)sender!).DataContext!;
        var chosen = await FilePicker.ShowAsync(this, new() { Mode = FilePickerMode.Folder, Path = Directory.Exists(setting.Path) ? setting.Path : null });
        if (chosen is [var path] && path != setting.Path)
        {
            setting.Path = path;
            Toast.Show(this, "Folder changed", "Snapshots that are already saved stay in the old folder.");
        }
    }

    /// <summary>Resets a page after the user confirms it.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private async void OnResetClick(object? sender, RoutedEventArgs e)
    {
        var page = (SettingsPage)((Button)sender!).DataContext!;
        if (await Dialog.ConfirmAsync(this, $"Reset {page.Name}?", "Every setting on this page goes back to the value that Miru starts with.", "Reset this page"))
        {
            page.ResetCommand.Execute(null);
            Toast.Show(this, "Settings reset");
        }
    }
}
