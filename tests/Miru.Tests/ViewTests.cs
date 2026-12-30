using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks what happens in the window when the user does something, and what Miru answers.</summary>
public sealed class ViewTests : IDisposable
{
    /// <summary>The application.</summary>
    private readonly MainViewModel _main = SampleApplication.Show();

    /// <summary>The window.</summary>
    private readonly MainWindow _window;

    /// <summary>Opens the window.</summary>
    public ViewTests()
    {
        _window = new() { DataContext = _main };
        _window.Show();
    }

    /// <inheritdoc />
    public void Dispose() => _window.Close();

    /// <summary>The menu of a process copies its values. A value that the system does not give cannot be copied.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task ProcessMenuCopies()
    {
        _main.PageIndex = 2;
        Dispatcher.UIThread.RunJobs();
        var table = Find<Table>();
        var row = _main.Processes.Visible.First(row => row.Path is not null);
        var menu = Assert.IsType<MenuFlyout>(table.RowMenu);
        table.SelectedItem = row;
        Dispatcher.UIThread.RunJobs();
        menu.ShowAt(table.GetVisualDescendants().OfType<TableRow>().First(item => item.IsSelected));
        Dispatcher.UIThread.RunJobs();
        var items = menu.Items.OfType<MenuItem>().ToList();
        Assert.Equal(["Copy name", "Copy ID", "Copy path"], items.Select(item => item.Header));
        foreach (var (item, text) in items.Zip([row.Process.Name, $"{row.Process.ProcessId}", row.Path]))
        {
            Assert.True(item.IsEnabled);
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(text, await _window.Clipboard!.TryGetTextAsync());
        }

        Assert.Equal("Copied", Find<Toast>().Title);
    }

    /// <summary>The names of properties, variables and services keep their capitals. Labels are read more easily than they are copied.</summary>
    /// <param name="kind">The kind of hardware.</param>
    /// <param name="names">How values are named.</param>
    /// <param name="name">A name on the page.</param>
    [AvaloniaTheory]
    [InlineData("cpu", "Properties", "NumberOfCores")]
    [InlineData("variables", "Labels", "ComSpec")]
    [InlineData("variables", "Properties", "ComSpec")]
    public void ExactNamesKeepTheirCapitals(string kind, string names, string name)
    {
        _main.Settings.Readings.Single(reading => reading.Title == "System").IsOn = true;
        _main.Settings.ValueNames.Selected = names;
        _main.Show(SampleComputer.Snapshot);
        _main.PageIndex = 1;
        _main.Hardware.Open(_main.Hardware.Pages.Single(page => page.Kind.Id == kind));
        Dispatcher.UIThread.RunJobs();
        var table = _window.GetVisualDescendants().OfType<Table>().Single(table => table.IsEffectivelyVisible);
        Assert.Contains(table.GetVisualDescendants().OfType<TableCell>(), cell => cell.Text == name);
        Assert.DoesNotContain(_window.GetVisualDescendants().OfType<DetailList>(), list => list.IsEffectivelyVisible);
    }

    /// <summary>Miru asks before it resets a page, and does nothing without a yes.</summary>
    /// <param name="answer">The button.</param>
    /// <param name="limit">The limit afterwards.</param>
    [AvaloniaTheory]
    [InlineData("Cancel", 70)]
    [InlineData("Reset this page", 90)]
    public void ResetAsksFirst(string answer, int limit)
    {
        _main.PageIndex = 4;
        _main.SettingsPages.Nav.Selected = _main.SettingsPages.Nav.Visible.Single(page => page.Name == "Alerts");
        _main.Settings.ProcessorLimit.Limit = 70;
        Dispatcher.UIThread.RunJobs();
        Click(_window, "Reset this page");
        var dialog = Find<Dialog>();
        Assert.Equal((70, "Reset Alerts?"), (_main.Settings.ProcessorLimit.Limit, dialog.Title));
        Click(dialog, answer);
        Assert.Equal(limit, _main.Settings.ProcessorLimit.Limit);
        Assert.Equal(limit == 90, _window.GetVisualDescendants().OfType<Toast>().Any());
    }

    /// <summary>Presses a button.</summary>
    /// <param name="parent">What holds the button.</param>
    /// <param name="text">What is on it.</param>
    private static void Click(Control parent, string text)
    {
        var button = parent.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible && Equals(button.Content, text));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Finds the last control of a type in the window.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <returns>The control.</returns>
    private T Find<T>()
        where T : Control => _window.GetVisualDescendants().OfType<T>().Last();
}
