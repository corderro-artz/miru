using System.Text.Json;
using System.Text.Json.Serialization;
using Vaporsoft.Miru.Models;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks how the snapshot of a computer becomes the pages of the application.</summary>
public sealed class HardwareCatalogTests
{
    /// <summary>What the sample computer must look like.</summary>
    private static readonly IReadOnlyList<HardwareKind> Expected = JsonSerializer.Deserialize<HardwareKind[]>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sample", "hardware.json")),
        new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } })!;

    /// <summary>The kinds in <c>hardware.json</c>.</summary>
    public static TheoryData<string> Kinds => [.. Expected.Select(kind => kind.Id)];

    /// <summary>Every kind shows its values with the right labels, units and systems.</summary>
    /// <param name="id">The kind.</param>
    [Theory]
    [MemberData(nameof(Kinds))]
    public void ValuesAreShown(string id)
    {
        var expected = Expected.Single(kind => kind.Id == id);
        var actual = Read(id, SampleComputer.Snapshot);

        Assert.Equal(
            (expected.Group, expected.Glyph, expected.Name, expected.Summary, expected.Source, expected.State, expected.Message),
            (actual.Group, actual.Glyph, actual.Name, actual.Summary, actual.Source, actual.State, actual.Message));
        Assert.Equal(expected.Items.Select(item => item.Name), actual.Items.Select(item => item.Name));
        Assert.Equal(expected.Items.SelectMany(item => item.Shared), actual.Items.SelectMany(item => item.Shared));
        Assert.Equal(expected.Items.SelectMany(item => item.SystemOnly), actual.Items.SelectMany(item => item.SystemOnly));
    }

    /// <summary>A total needs a core count for every socket.</summary>
    [Fact]
    public void CoreTotalNeedsEverySocket()
    {
        var known = new ProcessorSnapshot { Name = "First", NumberOfCores = 8 };
        var unknown = new ProcessorSnapshot { Name = "Second" };
        var zero = new ProcessorSnapshot { Name = "Third", NumberOfCores = 0 };

        Assert.Equal("–", Summary(unknown));
        Assert.Equal("–", Summary(known, unknown));
        Assert.Equal("–", Summary(known, zero));
        Assert.Equal("16 cores", Summary(known, known));

        static string Summary(params ProcessorSnapshot[] processors) =>
            Read("cpu", new() { Processors = SampleComputer.Ok("Win32_Processor", processors) }).Summary;
    }

    /// <summary>Every type of the library is shown: one page for each, and the page Processes.</summary>
    [Fact]
    public void EveryTypeIsShown()
    {
        var types = HardwareCatalog.Types.Select(type => type.Type).Append(SnapshotTypes.Processes).ToList();
        Assert.Equal(types.Count, types.Distinct().Count());
        Assert.Equal(SnapshotTypes.All, types.Aggregate((all, type) => all | type));
    }

    /// <summary>A type with many small entries shows one row for each.</summary>
    [Fact]
    public void ListsShowOneRowForEachEntry()
    {
        var services = Read("services", SampleComputer.Snapshot);
        Assert.Equal((2, "2"), (services.Count, services.Summary));
        Assert.Equal(["Application Layer Gateway Service: Stopped", "Print Spooler: Running"], services.Items[0].Shared.Select(value => $"{value.Label}: {value.Value}"));

        var variables = Read("variables", SampleComputer.Snapshot);
        Assert.Equal([("ComSpec", @"C:\Windows\system32\cmd.exe"), ("PATH", "Hidden")], variables.Items[0].Shared.Select(value => (value.Label, value.Value)));
    }

    /// <summary>A reading that did not work says so, and why.</summary>
    /// <param name="error">What the library answered.</param>
    /// <param name="isSupported">Whether the system knows the type.</param>
    /// <param name="state">The state to show.</param>
    /// <param name="message">A part of the message to show.</param>
    [Theory]
    [InlineData("Access to the path '/sys/firmware/dmi/tables/DMI' is denied.", true, ReadState.Locked, "administrators only")]
    [InlineData("The RPC server is unavailable.", true, ReadState.Failed, "The RPC server is unavailable.")]
    [InlineData("Not supported ", false, ReadState.Unsupported, "“Not supported”")]
    public void FailuresAreShown(string error, bool isSupported, ReadState state, string message)
    {
        var kind = Read("ram", new() { PhysicalMemory = new() { Error = error, IsSupported = isSupported, Source = "/sys" } });
        Assert.Equal(state, kind.State);
        Assert.Contains(message, kind.Message, StringComparison.Ordinal);
        Assert.Empty(kind.Items);
    }

    /// <summary>A reading with parts missing shows its values, and what the system refused.</summary>
    [Fact]
    public void WarningsAreShown()
    {
        var kind = Read("bios", new()
        {
            Bios = SnapshotResult<BiosSnapshot>.Ok(new() { Manufacturer = "Sample" }, "/sys", 1, ["Access to the path 'product_serial' is denied."]),
        });
        Assert.Equal(ReadState.Partial, kind.State);
        Assert.Contains("product_serial", kind.Message, StringComparison.Ordinal);
        Assert.Equal("Maker", Assert.Single(kind.Items[0].Shared).Label);
    }

    /// <summary>Two parts with the same name can be told apart.</summary>
    [Fact]
    public void NamesAreUnique()
    {
        var kind = Read("snd", new() { SoundDevices = SampleComputer.Ok("Win32_SoundDevice", new SoundDeviceSnapshot[] { new() { Name = "USB Audio" }, new() { Name = "USB Audio" }, new() }) });
        Assert.Equal(["USB Audio", "USB Audio (2)", "Sound 3"], kind.Items.Select(item => item.Name));
    }

    /// <summary>A type that is not in the snapshot gives nothing.</summary>
    [Fact]
    public void AbsentTypesGiveNothing() =>
        Assert.All(HardwareCatalog.Types, type => Assert.Null(type.Read(new MachineSnapshot())));

    /// <summary>Reads one kind.</summary>
    /// <param name="id">The kind.</param>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The kind with its values.</returns>
    private static HardwareKind Read(string id, MachineSnapshot snapshot) =>
        HardwareCatalog.Types.Single(type => type.Id == id).Read(snapshot)!;
}
