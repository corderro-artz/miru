using Vaporsoft.Miru.Naming;

namespace Vaporsoft.Miru.Models;

/// <summary>How the application shows one type of the Akira library.</summary>
/// <param name="id">The key of the kind.</param>
/// <param name="group">The heading it is listed under.</param>
/// <param name="glyph">The name of its glyph in the design system.</param>
/// <param name="name">The name of the kind.</param>
/// <param name="type">The type in the library.</param>
public abstract class HardwareType(string id, string group, string glyph, string name, SnapshotTypes type)
{
    /// <summary>The key of the kind.</summary>
    public string Id { get; } = id;

    /// <summary>The heading it is listed under.</summary>
    public string Group { get; } = group;

    /// <summary>The name of its glyph in the design system.</summary>
    public string Glyph { get; } = glyph;

    /// <summary>The name of the kind.</summary>
    public string Name { get; } = name;

    /// <summary>The type in the library.</summary>
    public SnapshotTypes Type { get; } = type;

    /// <summary>Whether each part is one row, for types with many small parts.</summary>
    public virtual bool IsList => false;

    /// <summary>Whether the source represents an inventory rather than a singleton.</summary>
    public virtual bool IsCollection => true;

    /// <summary>The kind before its first reading.</summary>
    public HardwareKind Waiting => Without(ReadState.Waiting, string.Empty, "The first reading is on its way.");

    /// <summary>The kind when the user has turned it off.</summary>
    public HardwareKind Off => Without(ReadState.Off, "Off", "You can turn it on in Settings, under What is read.");

    /// <summary>Reads the kind from a snapshot.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The kind, or null if the snapshot does not contain it.</returns>
    public HardwareKind? Read(MachineSnapshot snapshot) => Read(snapshot, compare: false);

    /// <summary>Includes exact values for comparing snapshots only.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="compare">Whether to include exact values.</param>
    /// <returns>The kind, or null if it is absent.</returns>
    /// <param name="showSystemValues">Whether platform-specific fields may supply a heading.</param>
    internal abstract HardwareKind? Read(MachineSnapshot snapshot, bool compare, bool showSystemValues = true);

    /// <summary>Creates the kind without any parts.</summary>
    /// <param name="state">What came back.</param>
    /// <param name="summary">The shortest useful answer.</param>
    /// <param name="message">Why there are no values.</param>
    /// <returns>The kind.</returns>
    protected HardwareKind Without(ReadState state, string summary, string message) =>
        new(Id, Group, Glyph, Name, summary, state, message, []);
}

/// <summary>How the application shows one type of the Akira library, with its values.</summary>
/// <typeparam name="T">The snapshot type.</typeparam>
/// <param name="id">The key of the kind.</param>
/// <param name="group">The heading it is listed under.</param>
/// <param name="glyph">The name of its glyph in the design system.</param>
/// <param name="name">The name of the kind.</param>
/// <param name="type">The type in the library.</param>
/// <param name="select">Takes the result of this type from a snapshot.</param>
public sealed class HardwareType<T>(
    string id, string group, string glyph, string name, SnapshotTypes type, Func<MachineSnapshot, SnapshotResult<T[]>?> select)
    : HardwareType(id, group, glyph, name, type)
{
    /// <summary>Creates a type of which a computer has only one.</summary>
    /// <param name="id">The key of the kind.</param>
    /// <param name="group">The heading it is listed under.</param>
    /// <param name="glyph">The name of its glyph in the design system.</param>
    /// <param name="name">The name of the kind.</param>
    /// <param name="type">The type in the library.</param>
    /// <param name="select">Takes the result of this type from a snapshot.</param>
    public HardwareType(string id, string group, string glyph, string name, SnapshotTypes type, Func<MachineSnapshot, SnapshotResult<T>?> select)
        : this(id, group, glyph, name, type, snapshot => AsList(select(snapshot)))
    {
        IsCollection = false;
    }

    /// <inheritdoc />
    public override bool IsCollection { get; } = true;

    /// <summary>Names one part.</summary>
    public Func<T, string?> Title { get; init; } = _ => null;

    /// <summary>Writes the shortest useful answer for all parts. Without it, that is their number.</summary>
    public Func<T[], string?> Summarize { get; init; } = parts => $"{parts.Length}";

    /// <summary>Leaves out parts that the system lists but does not use.</summary>
    public Func<T, bool> IsShown { get; init; } = _ => true;

    /// <summary>What to say when the computer has none.</summary>
    public string Missing { get; init; } = "The system lists none on this computer.";

    /// <summary>The values of one part.</summary>
    public IReadOnlyList<ValueDefinition<T>> Values { get; init; } = [];

    /// <summary>Shows each part as one row instead, for types with many small parts.</summary>
    public Func<T, HardwareValue>? Row { get; init; }

    /// <inheritdoc />
    public override bool IsList => Row is not null;

    /// <summary>An optional public slot or index within this reading, never a global hardware identifier.</summary>
    internal Func<T, string?>? Location { get; init; }

    /// <summary>One relationship proven by this same collection, if available.</summary>
    internal Func<T, MachineSnapshot, HardwareValue?>? Relation { get; init; }

    /// <summary>Whether a public location identifies an item only within the current desktop session.</summary>
    internal bool SessionLocation { get; init; }

    /// <summary>Chooses the display name of a product while keeping Title for comparison.</summary>
    internal Func<T, DeviceNames.DisplayName>? DeviceTitle { get; init; }

    /// <inheritdoc />
    internal override HardwareKind? Read(MachineSnapshot snapshot, bool compare, bool showSystemValues = true)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return select(snapshot) is not { } result ? null : Read(result, snapshot, compare, showSystemValues) with
        {
            Source = (result.Source ?? string.Empty).Replace("WMI:", string.Empty, StringComparison.Ordinal),
            Milliseconds = result.DurationMs,
            ReadAt = result.CollectedAtUtc.LocalDateTime,
        };
    }

    /// <summary>Turns the result of a single part into a list of one.</summary>
    /// <param name="result">The result.</param>
    /// <returns>The same result with a list.</returns>
    private static SnapshotResult<T[]>? AsList(SnapshotResult<T>? result) => result is null ? null : new()
    {
        Data = result.Success ? [result.Data] : null,
        Success = result.Success,
        IsSupported = result.IsSupported,
        Error = result.Error,
        Warnings = result.Warnings,
        Source = result.Source,
        CollectedAtUtc = result.CollectedAtUtc,
        DurationMs = result.DurationMs,
        IsPartial = result.IsPartial,
    };

    /// <summary>Makes sure that no two parts have the same name.</summary>
    /// <param name="items">The parts.</param>
    /// <param name="showSystemValues">Whether platform-only fields are visible when distinguishing twins.</param>
    /// <returns>The parts in their original order, with stable numbers for otherwise identical names.</returns>
    private static HardwareItem[] Unique(IEnumerable<HardwareItem> items, bool showSystemValues)
    {
        var parts = items.ToArray();
        var reserved = parts.Select(item => item.Name).ToHashSet(StringComparer.Ordinal);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var locations = parts.Where(item => item.SelectionKey.Location != null)
            .GroupBy(item => item.SelectionKey.Location!).Where(group => group.Count() == 1)
            .Select(group => group.Key).ToHashSet(StringComparer.Ordinal);
        var occurrences = new Dictionary<(bool Located, string Value), int>();
        // Choose suffixes and occurrence IDs independently of provider enumeration order. Only
        // name collisions need a content comparison; ordinary inventory keeps its published order.
        var ordered = parts.Index().GroupBy(pair => pair.Item.Name).SelectMany(group => group.Count() == 1 ? group.AsEnumerable()
            : group.OrderBy(pair => pair.Item.SelectionKey.Location, StringComparer.Ordinal)
                .ThenByDescending(pair => pair.Item.SelectionKey.Source, StringComparer.Ordinal)
                .ThenBy(pair => PublicFields(pair.Item), StringComparer.Ordinal));
        var result = new HardwareItem[parts.Length];
        foreach (var (index, original) in ordered)
        {
            var (location, source, _) = original.SelectionKey;
            var located = location != null && locations.Contains(location);
            var key = (located, located ? location! : source ?? string.Empty);
            var occurrence = occurrences[key] = occurrences.GetValueOrDefault(key) + 1;
            var item = original with { ReportedName = source, SelectionKey = (located ? location : null, located ? null : source, occurrence) };
            var count = counts.GetValueOrDefault(item.Name) + 1;
            while (count > 1 && reserved.Contains($"{item.Name} ({count})"))
            {
                count++;
            }

            counts[item.Name] = count;
            result[index] = count == 1 ? item : item with { Name = $"{item.Name} ({count})" };
        }

        return result;

        // A length prefix keeps arbitrary device strings distinct without retaining any private fields.
        string PublicFields(HardwareItem item) => string.Concat(item.Shared.Concat(showSystemValues ? item.SystemOnly : [])
            .Where(row => !row.IsPrivate).SelectMany(row => new[] { row.Property, PrivateText.Mask(row.Exact ?? row.Value) })
            .Select(text => $"{text.Length}:{text}"));
    }

    /// <summary>Reads the kind from its result.</summary>
    /// <param name="result">The result.</param>
    /// <param name="snapshot">The same collection, for verified relationships.</param>
    /// <param name="compare">Whether to include exact values.</param>
    /// <returns>The kind.</returns>
    /// <param name="showSystemValues">Whether platform-specific fields may supply a heading.</param>
    private HardwareKind Read(SnapshotResult<T[]> result, MachineSnapshot snapshot, bool compare, bool showSystemValues)
    {
        if (!result.Success)
        {
            var error = result.Error.Trim();
            return !result.IsSupported ? Without(ReadState.Unsupported, "None", $"{Missing} It answered “{error}”.")
                : error.Contains("denied", StringComparison.OrdinalIgnoreCase) ? Without(ReadState.Locked, "Admin", "The system shows this to administrators only.")
                : Without(ReadState.Failed, "Failed", $"The system answered “{error}”.");
        }

        var parts = result.Data.Where(IsShown).ToArray();
        if (parts.Length == 0)
        {
            return result.IsPartial
                ? Without(ReadState.Partial, "Incomplete", string.Join('\n', result.Warnings ?? []))
                : Without(ReadState.Empty, "None", Missing);
        }

        return Without(
            result.IsPartial ? ReadState.Partial : ReadState.Complete, Summarize(parts)?.Trim() ?? string.Empty, string.Join('\n', result.Warnings ?? [])) with
        {
            Count = parts.Length,
            Items = Row is { } row
                ? [new(Name, [.. parts.Select(row).OrderBy(value => value.Label, StringComparer.CurrentCultureIgnoreCase)], [])]
                : Unique(parts.Select((part, index) => Item(part, index, compare, showSystemValues, Relation?.Invoke(part, snapshot))), showSystemValues),
        };
    }

    /// <summary>Reads one part.</summary>
    /// <param name="part">The part.</param>
    /// <param name="index">Its place in the list.</param>
    /// <param name="compare">Whether to include exact values.</param>
    /// <returns>The part with its values.</returns>
    /// <param name="showSystemValues">Whether platform-specific fields may supply a heading.</param>
    /// <param name="relation">A verified related device from the same collection.</param>
    private HardwareItem Item(T part, int index, bool compare, bool showSystemValues, HardwareValue? relation)
    {
        var values = Values.Select(value => value.From(part, compare)).OfType<HardwareValue>().ToLookup(value => value.Systems is null);
        var product = DeviceTitle?.Invoke(part);
        var raw = Title(part)?.Trim();
        if (!showSystemValues && product?.Property is { } property && values[false].Any(row => row.Property == property))
        {
            product = null;
        }

        var title = product is null ? raw : product.Value.Text;
        var name = title is { Length: > 0 } ? title : $"{Name} {index + 1}";
        return new(product.HasValue ? PrivateText.Mask(name) : name, relation is null ? [.. values[true]] : [.. values[true], relation], [.. values[false]])
        {
            SelectionKey = ((!compare || !SessionLocation) && Location?.Invoke(part) is { Length: > 0 } address ? SessionLocation ? address : PrivateText.Mask(address) : null, PrivateText.Mask(product?.Original ?? raw ?? string.Empty), 0),
            // VideoProcessor and ProductName already have their own rows.
            SourceName = product is { Property: { } from, Original: { } original } && !values[true].Concat(values[false]).Any(row => row.Property == from)
                ? new("Name", original, from) : null,
        };
    }
}
