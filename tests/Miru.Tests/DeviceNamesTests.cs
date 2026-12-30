using System.Globalization;
using Vaporsoft.Miru.Naming;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks the public text selected for device headings.</summary>
public sealed class DeviceNamesTests
{
    /// <summary>Retains meaningful suffixes, the source property and its original spelling.</summary>
    /// <param name="name">The reported name.</param>
    /// <param name="expected">The heading.</param>
    [Theory]
    [InlineData("12th Gen Intel(R) Core(TM) i9-12900H", "12th Gen Intel Core i9-12900H")]
    [InlineData("Intel® Core™ i7-8700B CPU @ 3.20GHz", "Intel Core i7-8700B CPU @ 3.20GHz")]
    [InlineData("Intel(R) Core(TM) i9-12900H CPU", "Intel Core i9-12900H")]
    [InlineData("  AMD\t Ryzen 9 7950X   Processor ", "AMD Ryzen 9 7950X")]
    [InlineData("AMD Ryzen 9 7950X Processor Pro", "AMD Ryzen 9 7950X Processor Pro")]
    [InlineData("Apple M1", "Apple M1")]
    [InlineData("Custom (R) 42 CPU", "Custom (R) 42 CPU")]
    [InlineData("Test(TM) 123 Processor", "Test(TM) 123 Processor")]
    public void ProcessorKeepsModel(string name, string expected)
    {
        var result = DeviceNames.For(new ProcessorSnapshot { Name = name });

        Assert.Equal(expected, result.Text);
        Assert.Equal(nameof(ProcessorSnapshot.Name), result.Property);
        Assert.Equal(name, result.Original);
        Assert.Equal(expected, DeviceNames.For(new ProcessorSnapshot { Name = result.Text }).Text);
    }

    /// <summary>Only a matching, visible count replaces a core count in the title.</summary>
    [Fact]
    public void CountMustBeVisibleAndAccurate()
    {
        const string name = "AMD Ryzen 9 7950X 16-Core Processor";
        var processor = new ProcessorSnapshot { Name = name, NumberOfCores = 16 };

        Assert.Equal(name, DeviceNames.For(processor).Text);
        Assert.Equal("AMD Ryzen 9 7950X", DeviceNames.For(processor, showsCoreCount: true).Text);
        Assert.Equal(name, DeviceNames.For(new ProcessorSnapshot { Name = name, NumberOfCores = 8 }, showsCoreCount: true).Text);
        Assert.Equal(name, DeviceNames.For(new ProcessorSnapshot { Name = name }, showsCoreCount: true).Text);
    }

    /// <summary>A missing title uses the next public product field and keeps its provenance.</summary>
    [Fact]
    public void FallbackUsesActualProperty()
    {
        var graphics = DeviceNames.For(new VideoControllerSnapshot { Name = " ", VideoProcessor = " NVIDIA® GeForce RTX 4080 " });
        var adapter = DeviceNames.For(new NetworkAdapterSnapshot { ProductName = "Intel(R) Wi-Fi 6E AX210" });

        Assert.Equal("NVIDIA GeForce RTX 4080", graphics.Text);
        Assert.Equal(nameof(VideoControllerSnapshot.VideoProcessor), graphics.Property);
        Assert.Equal(" NVIDIA® GeForce RTX 4080 ", graphics.Original);
        Assert.Equal("Intel Wi-Fi 6E AX210", adapter.Text);
        Assert.Equal(nameof(NetworkAdapterSnapshot.ProductName), adapter.Property);
    }

    /// <summary>Neither the name of a connection nor an identifier supplies a missing product.</summary>
    [Fact]
    public void MissingNamesStayMissing()
    {
        Assert.Equal(default, DeviceNames.For(new ProcessorSnapshot { DeviceId = "CPU0" }));
        Assert.Equal(default, DeviceNames.For(new VideoControllerSnapshot { Name = "\t", VideoProcessor = " " }));
        Assert.Equal(default, DeviceNames.For(new NetworkAdapterSnapshot { NetConnectionId = "Ethernet", MacAddress = "private" }));
    }

    /// <summary>Only recognized names are translated. Raw sensor names and slot labels remain accessible.</summary>
    [Fact]
    public void SlotSensorAndProductNames()
    {
        var slot = DeviceNames.For(new PhysicalMemorySnapshot { DeviceLocator = "DIMM_A2" });
        Assert.Equal(("DIMM A2", "DIMM_A2"), (slot.Text, slot.Original));
        Assert.Equal("Bank 1", DeviceNames.For(new PhysicalMemorySnapshot { BankLabel = "Bank 1" }).Text);
        Assert.Equal("ASUS", DeviceNames.For(new ComputerSystemProductSnapshot { Name = " System Product Name ", Vendor = "ASUS" }).Text);
        Assert.Equal("CPU package (zone 0)", DeviceNames.For(new ThermalZoneSnapshot { InstanceName = "thermal_zone0 (x86_pkg_temp)" }).Text);
        Assert.Equal("TC0P", DeviceNames.For(new ThermalZoneSnapshot { InstanceName = "TC0P" }).Text);
        Assert.Equal("USB Audio", DeviceNames.For(new SoundDeviceSnapshot { ProductName = "USB Audio" }).Text);
    }

    /// <summary>Selection and cleanup preserve casing and qualifiers in every locale.</summary>
    /// <param name="culture">The current culture.</param>
    [Theory]
    [InlineData("en-US")]
    [InlineData("tr-TR")]
    public void ProductNamesAreCultureIndependent(string culture)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var adapter = new NetworkAdapterSnapshot { Name = "INTEL(R) I225-V #2", ProductName = "Other" };
            var graphics = new VideoControllerSnapshot { Name = "AMD Radeon(TM) Graphics", VideoProcessor = "Other" };

            Assert.Equal("INTEL I225-V #2", DeviceNames.For(adapter).Text);
            Assert.Equal("AMD Radeon Graphics", DeviceNames.For(graphics).Text);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
