using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia.Headless.XUnit;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.Reading;
using Vaporsoft.Miru.ViewModels;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Tests;

/// <summary>Checks when snapshots are saved, what is in them, and when they are deleted.</summary>
public sealed partial class SnapshotTests : IDisposable
{
    /// <summary>The moment at which the tests start.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 9, 30, 0, TimeSpan.FromHours(-6));

    /// <summary>A folder for this test only.</summary>
    private readonly string _parent = Directory.CreateTempSubdirectory("miru-").FullName;

    /// <summary>Every collector that the application created.</summary>
    private readonly List<FakeCollector> _collectors = [];

    /// <summary>The application.</summary>
    private readonly MainViewModel _main;

    /// <summary>What the next snapshot holds.</summary>
    private MachineSnapshot _computer = SampleComputer.Snapshot;

    /// <summary>Creates the application. It does not read on its own.</summary>
    public SnapshotTests() => _main = new(
        options =>
        {
            _collectors.Add(new(options));
            _collectors[^1].Send(_computer);
            return _collectors[^1];
        },
        snapshots: Folder);

    /// <summary>The folder with the snapshots. It does not exist yet.</summary>
    private string Folder => Path.Combine(_parent, "Snapshots");

    /// <summary>The names of the snapshots, oldest first.</summary>
    private IEnumerable<string?> Files => Directory.Exists(Folder) ? Directory.GetFiles(Folder).Select(Path.GetFileName).Order() : [];

    /// <summary>The settings.</summary>
    private AppSettings Settings => _main.Settings;

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_parent, recursive: true);

    /// <summary>The first snapshot is saved at once, and the next one a day later, also after a restart.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task SavesEveryDay()
    {
        await _main.SaveSnapshotAsync(Now);
        await _main.SaveSnapshotAsync(Now.AddHours(23));
        Assert.Equal(["miru-2026-12-24T15-30-00Z.json"], Files);
        await _main.SaveSnapshotAsync(Now.AddHours(24));
        Assert.Equal(["miru-2026-12-24T15-30-00Z.json", "miru-2026-12-25T15-30-00Z.json"], Files);
        Assert.Empty(_main.Alerts);
    }

    /// <summary>The schedule follows the setting. A clock that was set back does not stop it.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task ScheduleFollowsTheSetting()
    {
        Settings.SaveSnapshots.Selected = "Never";
        await _main.SaveSnapshotAsync(Now);
        Assert.Empty(Files);

        Settings.SaveSnapshots.Selected = "Every hour";
        await _main.SaveSnapshotAsync(Now);
        await _main.SaveSnapshotAsync(Now.AddMinutes(59));
        Assert.Single(Files);
        await _main.SaveSnapshotAsync(Now.AddHours(1));
        await _main.SaveSnapshotAsync(Now.AddDays(-30));
        Assert.Equal(3, Files.Count());
    }

    /// <summary>Every choice in the settings has a meaning.</summary>
    [Fact]
    public void ChoicesAreKnown()
    {
        Assert.Equal([null, TimeSpan.FromHours(1), TimeSpan.FromDays(1)], Settings.SaveSnapshots.Options.Select(option => SnapshotChoices.Schedules[option]));
        Assert.Equal([TimeSpan.FromDays(1), TimeSpan.FromDays(7), TimeSpan.FromDays(30), null], Settings.KeepSnapshots.Options.Select(option => SnapshotChoices.Lifetimes[option]));
    }

    /// <summary>Old snapshots are deleted when a new one is saved. Files that Miru did not make are never touched.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task OldSnapshotsAreDeleted()
    {
        Directory.CreateDirectory(Folder);
        string[] others = ["miru-2020-01-01.json", "miru-2020-01-01T00-00-00Z.json.bak", "notes.txt"];
        foreach (var name in others.Concat(["miru-2026-12-10T15-30-00Z.json", "miru-2026-12-20T15-30-00Z.json"]))
        {
            await File.WriteAllTextAsync(Path.Combine(Folder, name), "{}", TestContext.Current.CancellationToken);
        }

        Settings.KeepSnapshots.Selected = "Always";
        await _main.SaveSnapshotAsync(Now);
        Assert.Contains("miru-2026-12-10T15-30-00Z.json", Files);

        Settings.KeepSnapshots.Selected = "7 days";
        await _main.SaveSnapshotAsync(Now.AddDays(1));
        string[] kept = [.. others, "miru-2026-12-20T15-30-00Z.json", "miru-2026-12-24T15-30-00Z.json", "miru-2026-12-25T15-30-00Z.json"];
        Assert.Equal(kept.Order(), Files);
    }

    /// <summary>Both desktop prefixes use the same JSON and can be compared without renaming a file.</summary>
    /// <returns>The comparison and retention checks.</returns>
    [AvaloniaFact]
    public async Task ReadsBothPrefixesAndOnlyExpiresMiruFiles()
    {
        var folder = new SnapshotFolder(() => Folder);
        var json = SnapshotJson.Write(_computer, Settings);
        folder.Save(json, Now);
        var legacy = Path.Combine(Folder, "akira-2026-12-24T15-30-00Z.json");
        File.Copy(Assert.Single(folder.Files()).Path, legacy);
        folder.Save(json, Now);
        await File.WriteAllTextAsync(Path.Combine(Folder, "other-2026-12-24T15-30-00Z.json"), json, TestContext.Current.CancellationToken);

        var saved = folder.Files().ToArray();
        Assert.Equal(3, saved.Length);
        var old = Assert.Single(saved, file => file.IsLegacy);
        var current = Assert.Single(saved, file => !file.IsLegacy && file.Sequence == 1);
        Assert.NotEqual(old.Name, current.Name);
        Assert.Equal(SnapshotFolder.Read(old).MachineName, SnapshotFolder.Read(current).MachineName);
        Assert.Equal(2, saved.Max(file => file.Sequence));

        await _main.Snapshots.RefreshAsync();
        _main.Snapshots.Before = old;
        _main.Snapshots.After = current;
        await _main.Snapshots.RefreshAsync();
        Assert.True(_main.Snapshots.CanCompare);
        Assert.Empty(_main.Snapshots.Changes);

        folder.DeleteBefore(Now.AddDays(1));
        Assert.Equal(old, Assert.Single(folder.Files()));
        Assert.Equal(json, File.ReadAllText(legacy));
        Assert.Null(folder.Last);
        Assert.True(File.Exists(Path.Combine(Folder, "other-2026-12-24T15-30-00Z.json")));
    }

    /// <summary>A snapshot holds every type that is turned on, and the library can read it again.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task HoldsWhatIsTurnedOn()
    {
        Settings.Readings.Single(reading => reading.Title == "Software").IsOn = false;
        await _main.SaveSnapshotAsync(Now);
        var options = Assert.Single(_collectors).Options;
        Assert.Equal(SnapshotTypes.All & ~SnapshotTypes.Software & ~SnapshotTypes.EnvironmentVariables, options.Types);
        Assert.False(options.IncludeEnvironmentValues || options.IncludeProcessCommandLines || options.RequestElevation);

        var saved = JsonSerializer.Deserialize(Read(), AkiraJsonContext.Default.MachineSnapshot)!;
        Assert.Equal("WORKSTATION-01", saved.MachineName);
        Assert.Equal(SampleComputer.Snapshot.DiskDrives!.Data!.Select(disk => disk.Model), saved.DiskDrives!.Data!.Select(disk => disk.Model));
        Assert.All(saved.DiskDrives.Data!, disk => Assert.Equal("Hidden", disk.SerialNumber));
    }

    /// <summary>Hidden values are in the file only after the user shows them.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task HiddenValuesStayOut()
    {
        Settings.Readings.Single(reading => reading.Title == "System").IsOn = true;
        var identifiers = HardwareCatalog.Types.Where(type => type.Type != SnapshotTypes.EnvironmentVariables)
            .SelectMany(type => type.Read(SampleComputer.Snapshot)?.Items ?? [])
            .SelectMany(item => item.Shared.Concat(item.SystemOnly)).Where(value => value.IsPrivate).Select(value => value.Value).ToList();
        Assert.NotEmpty(identifiers);

        await _main.SaveSnapshotAsync(Now);
        var text = Read();
        Assert.All(identifiers, value => Assert.DoesNotContain($"\"{value}\"", text, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("cmd.exe", text, StringComparison.Ordinal);

        (Settings.HideIdentifiers.IsOn, Settings.HideVariables.IsOn, Settings.HideCommandLines.IsOn) = (false, false, false);
        await _main.SaveSnapshotAsync(Now.AddDays(1));
        Assert.True(_collectors[^1].Options is { IncludeEnvironmentValues: true, IncludeProcessCommandLines: true });
        text = Read();
        Assert.Contains("SAMPLE-0001", text, StringComparison.Ordinal);
        Assert.Contains("cmd.exe", text, StringComparison.Ordinal);
    }

    /// <summary>Every property of the library that identifies a computer is known, also one that a new version adds.</summary>
    [Fact]
    public void IdentifiersAreKnown()
    {
        var names = typeof(MachineSnapshot).Assembly.GetTypes()
            .Where(type => type.Name.EndsWith("Snapshot", StringComparison.Ordinal))
            .SelectMany(type => type.GetProperties())
            .Select(property => property.Name).Where(name => Identifier().IsMatch(name));
        Assert.Empty(names.Select(JsonNamingPolicy.CamelCase.ConvertName).Except(SnapshotJson.Identifiers));
    }

    /// <summary>Snapshots with numeric identifiers can be read and compared with the standard privacy settings.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task NumericIdentifiersAreHiddenAndSnapshotsCanBeCompared()
    {
        _computer = With(new()
        {
            Volumes = SampleComputer.Ok("Win32_Volume", new VolumeSnapshot[] { new() { Name = @"C:\", SerialNumber = uint.MaxValue, FileSystem = "NTFS" } }),
            DiskPartitions = SampleComputer.Ok("Win32_DiskPartition", new DiskPartitionSnapshot[] { new() { OtherIdentifyingInfo = ulong.MaxValue } }),
        });
        await _main.SaveSnapshotAsync(Now);

        _computer = With(new()
        {
            Volumes = SampleComputer.Ok("Win32_Volume", new VolumeSnapshot[] { new() { Name = @"C:\", SerialNumber = 42, FileSystem = "exFAT" } }),
            DiskPartitions = _computer.DiskPartitions,
        });
        await _main.SaveSnapshotAsync(Now.AddDays(1));

        await _main.Snapshots.RefreshAsync();
        Assert.True(_main.Snapshots.CanCompare);
        Assert.Equal("Volumes", Assert.Single(_main.Snapshots.Changes).Name);
        Assert.All(_main.Snapshots.Saved, file =>
        {
            using var json = JsonDocument.Parse(File.ReadAllText(file.Path));
            var root = json.RootElement;
            Assert.Equal(JsonValueKind.Null, root.GetProperty("volumes").GetProperty("data")[0].GetProperty("serialNumber").ValueKind);
            Assert.Equal(JsonValueKind.Null, root.GetProperty("diskPartitions").GetProperty("data")[0].GetProperty("otherIdentifyingInfo").ValueKind);

            var snapshot = SnapshotFolder.Read(file);
            Assert.Null(Assert.Single(snapshot.Volumes!.Data!).SerialNumber);
            Assert.Null(Assert.Single(snapshot.DiskPartitions!.Data!).OtherIdentifyingInfo);
        });

        Settings.HideIdentifiers.IsOn = false;
        await _main.SaveSnapshotAsync(Now.AddDays(2));
        var visible = JsonSerializer.Deserialize(Read(), AkiraJsonContext.Default.MachineSnapshot)!;
        Assert.Equal(42u, Assert.Single(visible.Volumes!.Data!).SerialNumber);
        Assert.Equal(ulong.MaxValue, Assert.Single(visible.DiskPartitions!.Data!).OtherIdentifyingInfo);
    }

    /// <summary>Files from 0.4.0-alpha can contain the text Hidden in place of a number.</summary>
    [Fact]
    public void ReadsLegacyHiddenNumbers()
    {
        const string text = """
            {
              "akiraVersion": "1.0.0-beta.2+legacy",
              "volumes": { "success": true, "data": [{ "serialNumber": "Hidden" }, { "serialNumber": 42 }] },
              "diskPartitions": { "success": true, "data": [{ "otherIdentifyingInfo": "Hidden" }] },
              "diskDrives": { "success": true, "data": [{ "serialNumber": "Hidden" }] }
            }
            """;
        var folder = new SnapshotFolder(() => Folder);
        folder.Save(text, Now);
        var snapshot = SnapshotFolder.Read(Assert.Single(folder.Files()));
        Assert.Null(snapshot.Volumes!.Data![0].SerialNumber);
        Assert.Equal(42u, snapshot.Volumes.Data[1].SerialNumber);
        Assert.Null(Assert.Single(snapshot.DiskPartitions!.Data!).OtherIdentifyingInfo);
        Assert.Equal("Hidden", Assert.Single(snapshot.DiskDrives!.Data!).SerialNumber);
        Assert.Equal(text, Read());
    }

    /// <summary>Other invalid numbers still make a file unreadable.</summary>
    /// <param name="text">The file.</param>
    [Theory]
    [InlineData("""{"volumes":{"data":[{"serialNumber":"invalid"}]}}""")]
    [InlineData("""{"volumes":{"data":[{"serialNumber":"Hidden","capacity":"Hidden"}]}}""")]
    public void RejectsInvalidNumbers(string text)
    {
        var folder = new SnapshotFolder(() => Folder);
        folder.Save(text, Now);
        Assert.Throws<JsonException>(() => SnapshotFolder.Read(Assert.Single(folder.Files())));
    }

    /// <summary>Each value of a list is hidden, so that the file keeps its form.</summary>
    [Fact]
    public void ListsAreHidden()
    {
        var snapshot = new MachineSnapshot { NetworkAdapters = SampleComputer.Ok("Win32_NetworkAdapter", new NetworkAdapterSnapshot[] { new() { NetworkAddresses = ["001122334455", "66778899AABB"] } }) };
        var adapter = JsonNode.Parse(SnapshotJson.Write(snapshot, new()))!["networkAdapters"]!["data"]![0]!;
        Assert.Equal(["Hidden", "Hidden"], adapter["networkAddresses"]!.AsArray().Select(value => (string?)value));
    }

    /// <summary>Identifiers are also hidden inside other texts, such as the path of an account in the registry.</summary>
    /// <param name="text">What the system gives.</param>
    /// <param name="expected">What is in the file.</param>
    [Theory]
    [InlineData(@"HKU\S-1-5-21-1111111111-2222222222-3333333333-1001\Software\Run", @"HKU\Hidden\Software\Run")]
    [InlineData(@"\\?\Volume{12345678-90ab-cdef-1234-567890abcdef}\", @"\\?\Volume{Hidden}\")]
    [InlineData("Adapter 12345678-90ab-cdef-1234-567890abcdef", "Adapter Hidden")]
    [InlineData("Device {12345678-90AB-CDEF-1234-567890ABCDEF}", "Device {Hidden}")]
    [InlineData("Adapter 00:11:22:AA:BB:CC", "Adapter Hidden")]
    [InlineData(@"HKU\S-1-5-19\Software", @"HKU\S-1-5-19\Software")]
    [InlineData("2026-12-24 10:14:08", "2026-12-24 10:14:08")]
    public void IdentifiersInTextsAreHidden(string text, string expected)
    {
        var snapshot = new MachineSnapshot { StartupCommands = SampleComputer.Ok("Win32_StartupCommand", new StartupCommandSnapshot[] { new() { Location = text } }) };
        var settings = new AppSettings();
        Assert.Equal(expected, Location());
        settings.HideIdentifiers.IsOn = false;
        Assert.Equal(text, Location());

        string? Location() => (string?)JsonNode.Parse(SnapshotJson.Write(snapshot, settings))!["startupCommands"]!["data"]![0]!["location"];
    }

    /// <summary>A pause also pauses the snapshots, and without any type there is nothing to save.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task NothingIsSavedWithoutReading()
    {
        _main.Live.IsPaused = true;
        await _main.SaveSnapshotAsync(Now);
        _main.Live.IsPaused = false;
        foreach (var reading in Settings.Readings)
        {
            reading.IsOn = false;
        }

        await _main.SaveSnapshotAsync(Now);
        Assert.Empty(Files);
    }

    /// <summary>When a snapshot cannot be saved, Miru says so once and tries again an hour later.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task FailureIsReportedOnce()
    {
        await File.WriteAllTextAsync(Folder, "This file is in the way.", TestContext.Current.CancellationToken);
        await _main.SaveSnapshotAsync(Now);
        await _main.SaveSnapshotAsync(Now.AddMinutes(1));
        Assert.Single(_collectors);
        await _main.SaveSnapshotAsync(Now.AddHours(1));
        Assert.Equal(2, _collectors.Count);
        Assert.Equal("The snapshot could not be saved", Assert.Single(_main.Alerts).Title);

        File.Delete(Folder);
        await _main.SaveSnapshotAsync(Now.AddHours(2));
        Assert.Single(Files);
    }

    /// <summary>The folder can be changed. The next snapshot goes there, and the older ones stay where they are.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task FolderCanBeChanged()
    {
        Assert.Equal(Folder, Settings.SnapshotPath.Path);
        await _main.SaveSnapshotAsync(Now);
        var other = Path.Combine(_parent, "Other");
        Settings.SnapshotPath.Path = other;
        await _main.SaveSnapshotAsync(Now.AddMinutes(1));
        Assert.Single(Files);
        Assert.Equal("miru-2026-12-24T15-31-00Z.json", Path.GetFileName(Assert.Single(Directory.GetFiles(other))));

        Settings.SnapshotPath.Reset();
        Assert.Equal(Folder, Settings.SnapshotPath.Path);
    }

    /// <summary>The page about snapshots compares the newest two, and names what did not change.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task ComparesTheNewestTwo()
    {
        await _main.SaveSnapshotAsync(Now.AddDays(-1));
        await _main.SaveSnapshotAsync(Now);
        _computer = With(new()
        {
            Volumes = SampleComputer.Ok("Win32_Volume", new[] { SampleComputer.Volume("C:", "System", 1_000_000_000_000, 1_000_000_000, "NTFS") }),
            PhysicalMemory = SnapshotResult<PhysicalMemorySnapshot[]>.Fail("Win32_PhysicalMemory", "The table is damaged.", 1),
        });
        await _main.SaveSnapshotAsync(Now.AddDays(1));

        await _main.Snapshots.RefreshAsync();
        Assert.Equal([Now.AddDays(1), Now, Now.AddDays(-1)], _main.Snapshots.Saved.Select(saved => saved.At));
        Assert.Equal((Now, Now.AddDays(1)), (_main.Snapshots.Before?.At, _main.Snapshots.After?.At));
        var volumes = Assert.Single(_main.Snapshots.Changes);
        Assert.Equal("Volumes", volumes.Name);
        Assert.Contains(volumes.Before, value => value.Key == "File system, D:\\");
        Assert.DoesNotContain(volumes.After, value => value.Key == "File system, D:\\");
        Assert.Equal("Memory, Temperatures", _main.Snapshots.Missing);
        Assert.StartsWith("Computer, Product, Base board, BIOS, Processor, Graphics, Disk drives,", _main.Snapshots.Same, StringComparison.Ordinal);
    }

    /// <summary>Partial readings cannot establish that a field or an entire collection disappeared.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task IncompleteReadingsAreSkipped()
    {
        await _main.SaveSnapshotAsync(Now);
        _computer = With(new()
        {
            Bios = SnapshotResult<BiosSnapshot>.Ok(new() { Manufacturer = "Example" }, "BIOS", 1, ["Access denied"]),
            Volumes = SnapshotResult<VolumeSnapshot[]>.Ok([], "Volumes", 1, ["Access denied"]),
        });
        await _main.SaveSnapshotAsync(Now.AddDays(1));
        await _main.Snapshots.RefreshAsync();

        Assert.Empty(_main.Snapshots.Changes);
        Assert.Equal("BIOS, Volumes", _main.Snapshots.Incomplete);
        Assert.DoesNotContain("BIOS", _main.Snapshots.Same!, StringComparison.Ordinal);
        Assert.DoesNotContain("Volumes", _main.Snapshots.Same!, StringComparison.Ordinal);
    }

    /// <summary>Changing the system setting also updates the currently selected snapshots.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task ComparisonFollowsSystemValues()
    {
        _computer = With(new() { Bios = SampleComputer.Ok("BIOS", new BiosSnapshot { CurrentLanguage = "English" }) });
        await _main.SaveSnapshotAsync(Now);
        _computer = With(new() { Bios = SampleComputer.Ok("BIOS", new BiosSnapshot { CurrentLanguage = "French" }) });
        await _main.SaveSnapshotAsync(Now.AddDays(1));

        Settings.ShowSystemValues.IsOn = false;
        var page = _main.Snapshots;
        await page.RefreshAsync();
        Assert.Empty(page.Changes);

        var visible = new TaskCompletionSource();
        page.PropertyChanged += (_, _) =>
        {
            if (page.Changes.Count > 0)
            {
                visible.TrySetResult();
            }
        };
        Settings.ShowSystemValues.IsOn = true;
        await visible.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal("French", Assert.Single(Assert.Single(page.Changes).After).Value);
        var hidden = new TaskCompletionSource();
        page.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(page.Same) && page.Same?.Contains("BIOS", StringComparison.Ordinal) == true)
            {
                hidden.TrySetResult();
            }
        };
        Settings.ShowSystemValues.IsOn = false;
        await hidden.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Empty(page.Changes);
    }

    /// <summary>The exact number is visible if the formatted value hides a change.</summary>
    [Fact]
    public void ComparisonKeepsSingleBytes()
    {
        var type = HardwareCatalog.Types.Single(type => type.Type == SnapshotTypes.Volumes);
        var change = HardwareChange.Find(type, Volume(500_000_000_000), Volume(500_000_000_001), Settings)!;
        Assert.True(change.IsDifferent);
        Assert.Contains("500000000000", Assert.Single(change.Before).Value, StringComparison.Ordinal);
        Assert.Contains("500000000001", Assert.Single(change.After).Value, StringComparison.Ordinal);

        static MachineSnapshot Volume(ulong free) => new()
        {
            Volumes = SampleComputer.Ok("Volumes", new VolumeSnapshot[] { new() { FreeSpace = free } }),
        };
    }

    /// <summary>Identical entries count separately. A different order alone is not a change.</summary>
    [Fact]
    public void ComparisonCountsRepeatedRows()
    {
        var type = HardwareCatalog.Types.Single(type => type.Type == SnapshotTypes.UserAccounts);
        var change = HardwareChange.Find(type, Users("A"), Users("A", "A"), Settings)!;
        Assert.True(change.IsDifferent);
        Assert.Equal(["sample", "sample (2)"], change.After.Select(row => row.Key));
        Assert.False(HardwareChange.Find(type, Users("B", "A"), Users("A", "B"), Settings)!.IsDifferent);

        static MachineSnapshot Users(params string[] names) => new()
        {
            UserAccounts = SampleComputer.Ok("Users", names.Select(name => new UserAccountSnapshot { Name = "sample", FullName = name }).ToArray()),
        };
    }

    /// <summary>A new processor model is visible, but reordering indexed duplicate disks is not a hardware change.</summary>
    [Fact]
    public void ComparisonUsesProductAndLocation()
    {
        var cpu = HardwareCatalog.Types.Single(type => type.Type == SnapshotTypes.Processors);
        static MachineSnapshot Cpu(string model) => new() { Processors = SampleComputer.Ok("cpu", new ProcessorSnapshot[] { new() { Name = model } }) };
        Assert.True(HardwareChange.Find(cpu, Cpu("CPU A"), Cpu("CPU B"), Settings)!.IsDifferent);
        var disks = HardwareCatalog.Types.Single(type => type.Type == SnapshotTypes.DiskDrives);
        var a = new DiskDriveSnapshot { Index = 1, Model = "Twin", Size = 500 };
        var b = new DiskDriveSnapshot { Index = 2, Model = "Twin", Size = 900 };
        static MachineSnapshot Drives(params DiskDriveSnapshot[] values) => new() { DiskDrives = SampleComputer.Ok("disk", values) };
        Assert.False(HardwareChange.Find(disks, Drives(a, b), Drives(b, a), Settings)!.IsDifferent);
    }

    /// <summary>Identifiers in both row names and exact values stay private.</summary>
    [Fact]
    public void ComparisonMasksEmbeddedIdentifiers()
    {
        var type = HardwareCatalog.Types.Single(type => type.Type == SnapshotTypes.Volumes);
        var before = Volumes("00:11:22:33:44:55");
        var after = Volumes("AA:BB:CC:DD:EE:FF");
        var change = HardwareChange.Find(type, before, after, Settings)!;
        Assert.False(change.IsDifferent);
        Assert.All(change.Before, row =>
        {
            Assert.DoesNotContain("00:11", row.Key, StringComparison.Ordinal);
            Assert.DoesNotContain("00:11", row.Value, StringComparison.Ordinal);
        });

        Settings.HideIdentifiers.IsOn = false;
        Assert.True(HardwareChange.Find(type, before, after, Settings)!.IsDifferent);

        static MachineSnapshot Volumes(string address) => new()
        {
            Volumes = SampleComputer.Ok("Volumes", new VolumeSnapshot[] { new() { Name = $"Drive {address}" }, new() { Name = "Other" } }),
        };
    }

    /// <summary>The choice of the user stays when a snapshot is added, and a comparison can go back in time.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task ChoiceStaysWhenASnapshotIsAdded()
    {
        await _main.SaveSnapshotAsync(Now.AddDays(-1));
        await _main.SaveSnapshotAsync(Now);
        await _main.Snapshots.RefreshAsync();
        (_main.Snapshots.Before, _main.Snapshots.After) = (_main.Snapshots.Saved[0], _main.Snapshots.Saved[1]);
        await _main.SaveSnapshotAsync(Now.AddDays(1));
        await _main.Snapshots.RefreshAsync();
        Assert.Equal((Now, Now.AddDays(-1)), (_main.Snapshots.Before?.At, _main.Snapshots.After?.At));
        Assert.Empty(_main.Snapshots.Changes);

        // Deleted snapshots cannot be chosen any more.
        Directory.Delete(Folder, recursive: true);
        await _main.Snapshots.RefreshAsync();
        Assert.Null(_main.Snapshots.Before);
        Assert.False(_main.Snapshots.CanCompare);
        Assert.Equal("Two snapshots are needed", _main.Snapshots.EmptyTitle);
    }

    /// <summary>Files from before the byte-unit change, unversioned data and unknown formats are not interpreted.</summary>
    /// <param name="producer">The source library version.</param>
    [Theory]
    [InlineData("1.0.0-beta")]
    [InlineData("2.0.0")]
    [InlineData(null)]
    public void RefusesIncompatibleSnapshots(string? producer)
    {
        var folder = new SnapshotFolder(() => Folder);
        var text = new JsonObject { ["akiraVersion"] = producer }.ToJsonString();
        folder.Save(text, Now);
        Assert.Contains("incompatible", Assert.Throws<JsonException>(() => SnapshotFolder.Read(Assert.Single(folder.Files()))).Message, StringComparison.Ordinal);
    }

    /// <summary>A comparison hides what the settings hide, also when a snapshot was saved with it.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task ComparisonHidesIdentifiers()
    {
        Settings.HideIdentifiers.IsOn = false;
        await _main.SaveSnapshotAsync(Now);
        _computer = With(new() { DiskDrives = SampleComputer.Ok("Win32_DiskDrive", new[] { new DiskDriveSnapshot { Model = "Sample", SerialNumber = "SECRET-1" } }) });
        await _main.SaveSnapshotAsync(Now.AddDays(1));
        await _main.Snapshots.RefreshAsync();
        Assert.Contains(Assert.Single(_main.Snapshots.Changes).After, value => value.Value == "SECRET-1");

        Settings.HideIdentifiers.IsOn = true;
        await _main.Snapshots.RefreshAsync();
        Assert.DoesNotContain(Assert.Single(_main.Snapshots.Changes).After, value => value.Value == "SECRET-1");
    }

    /// <summary>A file that is not a snapshot gives a reason instead of a comparison.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task DamagedSnapshotIsReported()
    {
        await _main.SaveSnapshotAsync(Now);
        await _main.SaveSnapshotAsync(Now.AddDays(1));
        await File.WriteAllTextAsync(Path.Combine(Folder, Files.Last()!), "[", TestContext.Current.CancellationToken);
        await _main.Snapshots.RefreshAsync();
        Assert.False(_main.Snapshots.CanCompare);
        Assert.Equal("A snapshot could not be read", _main.Snapshots.EmptyTitle);
        Assert.Empty(_main.Snapshots.Changes);
    }

    /// <summary>The user can save a snapshot at any moment. A failure is reported every time.</summary>
    /// <returns>A task that ends with the test.</returns>
    [AvaloniaFact]
    public async Task SavesOnRequest()
    {
        Settings.SaveSnapshots.Selected = "Never";
        Assert.True(await _main.Snapshots.SaveAsync());
        Assert.Single(_main.Snapshots.Saved);

        Directory.Delete(Folder, recursive: true);
        await File.WriteAllTextAsync(Folder, "This file is in the way.", TestContext.Current.CancellationToken);
        Assert.False(await _main.Snapshots.SaveAsync());
        Assert.False(await _main.Snapshots.SaveAsync());
        Assert.Equal(2, _main.Alerts.Count);

        foreach (var reading in Settings.Readings)
        {
            reading.IsOn = false;
        }

        Assert.False(await _main.Snapshots.SaveAsync());
        Assert.Equal("Every type is turned off in Settings, under What is read.", _main.Alerts[0].Detail);
    }

    /// <summary>Changes the sample computer.</summary>
    /// <param name="next">The types that are different.</param>
    /// <returns>The computer.</returns>
    private static MachineSnapshot With(MachineSnapshot next) => SnapshotMerge.Combine(SampleComputer.Snapshot, next, SnapshotTypes.All);

    /// <summary>Finds names that sound like an identifier.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("Serial|Uuid|Guid|Sid$|UniqueId|Identifying(Number|Info)|(Mac|Permanent|Network)Address|DeviceId|SettingId|ProductId|AssetTag")]
    private static partial Regex Identifier();

    /// <summary>Reads the newest snapshot.</summary>
    /// <returns>What is in it.</returns>
    private string Read() => File.ReadAllText(Path.Combine(Folder, Files.Last()!));
}
