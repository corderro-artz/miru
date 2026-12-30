using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.Views;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks how the pages behave.</summary>
public sealed class PageTests
{
    /// <summary>The application.</summary>
    private readonly MainViewModel _main = SampleApplication.Show();

    /// <summary>The main window opts into a square Tray page; the shared frame owns profile-specific rendering.</summary>
    [AvaloniaFact]
    public void MainWindowUsesSquareTrayPage()
    {
        _main.PageIndex = 4;
        var window = new MainWindow { DataContext = _main };
        window.Show();
        try
        {
            foreach (var look in new[] { WindowLook.Tray, WindowLook.Bench, WindowLook.Lines, WindowLook.Chamber, WindowLook.System })
            {
                window.Look = look;
                Dispatcher.UIThread.RunJobs();
                var frame = window.GetVisualDescendants().OfType<VsWindowFrame>().Single();
                Assert.Equal(look, frame.Look);
                Assert.Equal(new Avalonia.CornerRadius(0), frame.PageCornerRadius);
                Assert.True(frame.ShowGrip);
                Assert.True(frame.ShowPin);
            }
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Processes sort by memory at first, and then by the column that the user chooses. The details stay.</summary>
    [AvaloniaFact]
    public void ProcessesSort()
    {
        _main.PageIndex = 2;
        var page = Assert.IsType<ProcessesViewModel>(_main.Page);
        var selected = page.Current;
        var window = new MainWindow { DataContext = _main };
        window.Show();
        var table = window.GetVisualDescendants().OfType<Table>().Single();
        Assert.Equal(page.Visible.OrderByDescending(row => row.Process.WorkingSetSize), table.Items.Cast<ProcessRow>());
        Assert.Same(selected, table.Items.First());

        (table.SortColumn, table.SortDescending) = (table.Columns.Single(column => column.Title == "Name"), false);
        Assert.Equal(page.Visible.OrderBy(row => row.Process.Name, StringComparer.CurrentCultureIgnoreCase), table.Items.Cast<ProcessRow>());
        Assert.Same(selected, page.Current);
        Assert.Same(selected, table.SelectedItem);
        window.Close();
    }

    /// <summary>In the window, a search that leaves a page out keeps it open, and the sidebar selects it again afterwards.</summary>
    [AvaloniaFact]
    public void SearchKeepsThePage()
    {
        _main.PageIndex = 1;
        var window = new MainWindow { DataContext = _main };
        window.Show();
        var nav = _main.Hardware.Nav;
        var page = nav.Visible[3];
        nav.Selected = page;
        nav.Query = "no hardware has this name";
        Dispatcher.UIThread.RunJobs();
        Assert.Null(nav.Selected);
        nav.Query = string.Empty;
        Dispatcher.UIThread.RunJobs();
        Assert.Same(page, nav.Current);
        Assert.Same(page, nav.Selected);
        window.Close();
    }

    /// <summary>In the window, every page keeps the part that was open on it.</summary>
    [AvaloniaFact]
    public void PagesKeepTheirPart()
    {
        _main.PageIndex = 1;
        var volumes = _main.Hardware.Pages.Single(page => page.Kind.Id == "vol");
        var disks = _main.Hardware.Pages.Single(page => page.Kind.Id == "disk");
        _main.Hardware.Open(volumes);
        var window = new MainWindow { DataContext = _main };
        window.Show();
        volumes.Part = volumes.Parts[^1];
        disks.Part = disks.Parts[^1];
        foreach (var page in new[] { disks, volumes, disks })
        {
            _main.Hardware.Open(page);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal((volumes.Parts[^1], disks.Parts[^1]), (volumes.Part, disks.Part));
        window.Close();
    }

    /// <summary>The details stay when a search leaves the process out.</summary>
    [Fact]
    public void DetailsStayDuringSearch()
    {
        _main.PageIndex = 2;
        var page = Assert.IsType<ProcessesViewModel>(_main.Page);
        var selected = page.Current;

        page.Query = "no process has this name";
        Assert.True(page.IsEmpty);
        Assert.Null(page.Selected);
        Assert.Same(selected, page.Current);

        page.Query = string.Empty;
        Assert.Same(selected, page.Selected);
    }

    /// <summary>All hardware remains available from its own main navigation destination.</summary>
    [Fact]
    public void HardwareHasItsOwnDestination()
    {
        _main.PageIndex = MainViewModel.PageNames.ToList().IndexOf("Hardware");
        Assert.Same(_main.Hardware, _main.Page);
        Assert.Contains(_main.Hardware.Pages, page => page.Kind.Id == "mon");
    }

    /// <summary>A new reading keeps the open part, the search and the rows that did not change.</summary>
    [Fact]
    public void ReadingKeepsThePlace()
    {
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "vol");
        _main.Hardware.Open(page);
        _main.Hardware.Nav.Query = "vol";
        page.Part = @"D:\";
        var changes = new List<object?>();
        page.Shared.CollectionChanged += (_, e) => changes.Add(((ValueRow)e.NewItems![0]!).Name);

        _main.Show(new() { Volumes = SampleComputer.Ok("Win32_Volume", new[] { SampleComputer.Volume("C", "System", 930, 130, "NTFS", isBoot: true), SampleComputer.Volume("D", "Media", 3_686, 2_000, "NTFS") }) });

        Assert.Equal(@"D:\", page.Part);
        Assert.Equal([@"C:\", @"D:\"], page.Parts);
        Assert.Equal("vol", _main.Hardware.Nav.Query);
        Assert.Same(page, _main.Hardware.Nav.Selected);
        Assert.Equal(["Free"], changes);
    }

    /// <summary>The first part opens when the open one is gone.</summary>
    [Fact]
    public void RemovedPartCloses()
    {
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "vol");
        page.Part = @"E:\";
        _main.Show(new() { Volumes = SampleComputer.Ok("Win32_Volume", new[] { SampleComputer.Volume("C", "System", 930, 130, "NTFS") }) });
        Assert.Equal((@"C:\", false), (page.Part, page.HasChoice));
    }

    /// <summary>The overview and hardware agree, and Properties and search retain the reported spelling.</summary>
    [Fact]
    public void ProductNamesRetainSource()
    {
        const string name = "Intel(R) Core(TM) i9-12900H CPU";
        _main.Show(new() { Processors = SampleComputer.Ok("Win32_Processor", new ProcessorSnapshot[] { new() { Name = name } }) });
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "cpu");

        Assert.Equal("Intel Core i9-12900H", page.Part);
        Assert.Equal(page.Part, _main.Overview.Components.Single(card => card.Kind.Id == page.Kind.Id).CardTitle);
        Assert.Equal(page.Part, Assert.Single(page.Shared, row => row.Name == "Name").Value);
        Assert.True(page.Matches("Intel(R) Core"));
        Assert.True(page.Matches("Intel Core"));
        _main.Settings.ValueNames.Selected = "Properties";
        Assert.Equal(name, Assert.Single(page.Shared, row => row.Name == "Name").Value);
    }

    /// <summary>A natural suffix and a cleaned duplicate remain separately selectable.</summary>
    [Fact]
    public void GraphicsNamesRemainDistinct()
    {
        _main.Show(new()
        {
            VideoControllers = SampleComputer.Ok("GPU", new VideoControllerSnapshot[]
            {
                new() { Name = "NVIDIA® GeForce RTX 4080" },
                new() { Name = "NVIDIA GeForce RTX 4080" },
                new() { Name = "NVIDIA GeForce RTX 4080 (2)" },
            }),
        });
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "gpu");

        Assert.Equal(["NVIDIA GeForce RTX 4080", "NVIDIA GeForce RTX 4080 (3)", "NVIDIA GeForce RTX 4080 (2)"], page.Parts);
        _main.Settings.ValueNames.Selected = "Properties";
        page.Part = page.Parts[1];
        Assert.Equal("NVIDIA GeForce RTX 4080", Assert.Single(page.Shared, row => row.Name == "Name").Value);
    }

    /// <summary>Hardware addresses embedded in adapter names stay out of titles and search.</summary>
    [Fact]
    public void AdapterTitlesMaskIdentifiers()
    {
        const string address = "00:11:22:33:44:55";
        _main.Show(new()
        {
            NetworkAdapters = SampleComputer.Ok("Network", new NetworkAdapterSnapshot[]
            {
                new() { Name = $"Intel(R) {address}", NetConnectionId = "Ethernet", ProductName = address, MacAddress = address, InterfaceIndex = 12 },
            }),
        });
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "net");

        Assert.Equal("Intel Hidden", page.Part);
        Assert.Equal(page.Part, _main.Overview.Components.Single(card => card.Kind.Id == page.Kind.Id).CardTitle);
        Assert.False(page.Matches(address));
        _main.Settings.ValueNames.Selected = "Properties";
        Assert.Equal("Intel(R) Hidden", Assert.Single(page.Shared, row => row.Name == "Name").Value);
    }

    /// <summary>Choosing the second identical drive follows its disk index after a reordering and a firmware rename.</summary>
    [Fact]
    public void DiskSelectionFollowsTheSlot()
    {
        static DiskDriveSnapshot Disk(uint index, string model) => new() { Index = index, Model = model };
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "disk");
        var one = Disk(1, "Twin");
        var two = Disk(2, "Twin");
        page.Show(new() { DiskDrives = SampleComputer.Ok("snapshot", new[] { one, two }) });
        page.Part = page.Parts[1];
        page.Show(new() { DiskDrives = SampleComputer.Ok("snapshot", new[] { one, Disk(2, "Revised") }) });
        Assert.Equal("Revised", page.Part);
        Assert.Contains(page.Shared, row => row.Name == "Index" && row.Value == "2");
    }

    /// <summary>Two unlocated cards can share a driver name but have different amounts of memory.</summary>
    [Fact]
    public void DuplicateCardsKeepTheirSelectionAndComparison()
    {
        var type = HardwareCatalog.Types.Single(type => type.Type == SnapshotTypes.VideoControllers);
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "gpu");
        var small = new VideoControllerSnapshot { Name = "Twin GPU", AdapterRam = 8UL << 30 };
        var large = new VideoControllerSnapshot { Name = "Twin GPU", AdapterRam = 16UL << 30 };
        static MachineSnapshot Cards(params VideoControllerSnapshot[] values) => new() { VideoControllers = SampleComputer.Ok("gpu", values) };
        var original = Cards(small, large);
        var reversed = Cards(large, small);
        page.Show(original);
        page.Part = page.Parts[1];
        var selected = page.Shared.Single(row => row.Name == "Graphics memory").Value;
        page.Show(reversed);
        Assert.Equal(selected, page.Shared.Single(row => row.Name == "Graphics memory").Value);
        Assert.False(HardwareChange.Find(type, original, reversed, _main.Settings)!.IsDifferent);
    }

    /// <summary>Adapter tabs identify their products while distinct connection names remain visible.</summary>
    [Fact]
    public void AdapterProductFollowsVisibility()
    {
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "net");
        Assert.True(page.HasChoice);
        Assert.DoesNotContain(page.SystemOnly, row => row.Name == "Product");
        Assert.Contains(page.Shared, row => row.Value == "Ethernet");
        _main.Settings.ValueNames.Selected = "Properties";
        Assert.Contains(page.SystemOnly, row => row.Name == "ProductName" && row.Value == page.Part);
        _main.Settings.ShowSystemValues.IsOn = false;
        Assert.Empty(page.SystemOnly);
        Assert.False(page.Matches("ProductName"));
    }

    /// <summary>A platform-only adapter fallback cannot leak into navigation after hiding platform fields.</summary>
    [Fact]
    public void HiddenProductStaysOutOfNameAndSearch()
    {
        _main.Show(new()
        {
            NetworkAdapters = SampleComputer.Ok("net", new NetworkAdapterSnapshot[]
        {
            new() { NetConnectionId = "Ethernet", ProductName = "Test adapter 007", InterfaceIndex = 3 },
        })
        });
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "net");
        Assert.True(page.Matches("Test adapter 007"));
        _main.Settings.ShowSystemValues.IsOn = false;
        Assert.False(page.Matches("Test adapter 007"));
        Assert.NotEqual("Test adapter 007", page.Part);
        _main.Settings.ShowSystemValues.IsOn = true;
        Assert.Equal("Test adapter 007", page.Part);
    }

    /// <summary>One sound device needs a visible name and distinct descriptions still matter.</summary>
    [Fact]
    public void SoundKeepsOneName()
    {
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "snd");
        Assert.DoesNotContain(page.Rows, row => row.Name is "Product" or "Description");
        _main.Show(new()
        {
            SoundDevices = SampleComputer.Ok("Sound", new SoundDeviceSnapshot[]
            {
                new() { Name = "USB Audio", ProductName = "USB   Audio", Description = "USB Audio output" },
            }),
        });
        Assert.Equal("USB Audio", Assert.Single(page.Shared).Value);
        Assert.Contains(page.SystemOnly, row => row.Value == "USB Audio output");
        _main.Settings.ValueNames.Selected = "Properties";
        Assert.Contains(page.Shared, row => row.Name == "ProductName" && row.Value == "USB   Audio");
        Assert.Contains(page.Shared, row => row.Name == "Name");
    }

    /// <summary>Only documented CPU vendor aliases are translated, and raw names remain searchable.</summary>
    [Theory]
    [InlineData("AuthenticAMD", "AMD")]
    [InlineData("GenuineIntel", "Intel")]
    [InlineData("GenuineIntel Corp", "GenuineIntel Corp")]
    public void ProcessorVendorAliases(string original, string expected)
    {
        _main.Show(new() { Processors = SampleComputer.Ok("CPU", new ProcessorSnapshot[] { new() { Manufacturer = original } }) });
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "cpu");
        Assert.Contains(page.Shared, row => row.Name == "Maker" && row.Value == expected);
        Assert.True(page.Matches(original));
        _main.Settings.ValueNames.Selected = "Properties";
        Assert.Contains(page.Shared, row => row.Name == "Manufacturer" && row.Value == original);
    }

    /// <summary>Only a complete match of vendor and model accounts for both rows.</summary>
    [Fact]
    public void GraphicsRetainDifferentModels()
    {
        var page = _main.Hardware.Pages.Single(page => page.Kind.Id == "gpu");
        Assert.DoesNotContain(page.Shared, row => row.Name is "Processor" or "Maker");
        Assert.Contains(page.Shared, row => row.Name == "Graphics memory" && row.Note != null);
        _main.Settings.ValueNames.Selected = "Properties";
        Assert.Contains(page.Shared, row => row.Name == "VideoProcessor");
        Assert.Contains(page.Shared, row => row.Name == "AdapterCompatibility");
        _main.Settings.ValueNames.Selected = "Labels";
        _main.Show(new()
        {
            VideoControllers = SampleComputer.Ok("Graphics", new VideoControllerSnapshot[]
            {
                new() { Name = "NVIDIA GeForce RTX 4080 SUPER", VideoProcessor = "GeForce RTX 4080", AdapterCompatibility = "NVIDIA" },
            }),
        });
        Assert.Contains(page.Shared, row => row.Name == "Processor" && row.Value == "GeForce RTX 4080");
        Assert.Contains(page.Shared, row => row.Name == "Maker" && row.Value == "NVIDIA");
    }

    /// <summary>A search also finds values that were read later.</summary>
    [Fact]
    public void SearchFindsNewValues()
    {
        _main.Show(new() { SoundDevices = SampleComputer.Ok("Win32_SoundDevice", new SoundDeviceSnapshot[] { new() { Name = "Brand new speaker" } }) });
        _main.Hardware.Nav.Query = "brand new";
        Assert.Equal("Sound", Assert.Single(_main.Hardware.Nav.Visible).Name);
    }
}
