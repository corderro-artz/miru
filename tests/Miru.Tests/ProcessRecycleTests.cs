using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Exercises the virtualized, seven-column Processes table in the real consumer window.</summary>
public sealed class ProcessRecycleTests
{
    /// <summary>Even after multiple viewport changes, every realized row must contain matching cells instead of an internal object.</summary>
    [AvaloniaFact]
    public void LargeProcessListKeepsAllSevenCellsWhenRecycled()
    {
        var main = SampleApplication.Create();
        var rows = Enumerable.Range(1, 535).Select(i => SampleComputer.Process($"fixture-{i:D3}", (uint)i, 0, (ulong)i << 20,
            0, (uint)i + 4, (uint)i + 20, 0, 0, 0, null)).ToArray();
        main.Show(new() { Processes = SampleComputer.Ok("fixture", rows) });
        main.PageIndex = 2;
        var window = new MainWindow { DataContext = main, Width = 1280, Height = 720 };
        window.Show();
        try
        {
            Draw();
            var table = window.GetVisualDescendants().OfType<Table>().Single();
            var list = table.GetVisualDescendants().OfType<ListBox>().Single();
            Assert.Equal(535, list.ItemCount);
            foreach (var index in new[] { 0, 240, 534, 8, 534 })
            {
                list.ScrollIntoView(index);
                Draw();
                var target = Assert.IsAssignableFrom<ListBoxItem>(list.ContainerFromIndex(index));
                Check(target);
                Assert.All(list.GetRealizedContainers().OfType<ListBoxItem>(), Check);
            }
        }
        finally
        {
            window.Close();
        }

        void Check(ListBoxItem item)
        {
            var cells = item.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible)
                .Select(t => t.Text).ToArray();
            Assert.DoesNotContain(cells, t => t?.Contains("Table+Slot", StringComparison.Ordinal) == true);
            Assert.Equal(7, cells.Length);
            var row = main.Processes.Visible.Single(r => r.Process.Name == cells[0]);
            var process = row.Process;
            string?[] expected = [process.Name, process.ProcessId?.ToString(CultureInfo.InvariantCulture), row.LoadText, Display.Bytes(process.WorkingSetSize),
                Display.Count(process.ThreadCount), Display.Count(process.HandleCount), Display.DayAndTime(process.CreationDate)];
            Assert.Equal(expected.AsEnumerable(), cells.AsEnumerable());
        }

        void Draw()
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
    }
}
