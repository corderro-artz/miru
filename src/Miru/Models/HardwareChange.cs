using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.Models;

/// <summary>The values of one kind of hardware in two snapshots.</summary>
/// <param name="Name">The name of the kind.</param>
/// <param name="Before">The names and values in the first snapshot.</param>
/// <param name="After">The names and values in the second snapshot.</param>
public sealed record HardwareChange(string Name, IReadOnlyList<KeyValuePair<string, string>> Before, IReadOnlyList<KeyValuePair<string, string>> After)
{
    /// <summary>Whether either reading lacks data. No changes can be confirmed for this kind.</summary>
    public bool Incomplete { get; init; }

    /// <summary>Whether anything is different.</summary>
    public bool IsDifferent => !Before.SequenceEqual(After);

    /// <summary>Compares one kind of hardware.</summary>
    /// <param name="type">How the kind is read.</param>
    /// <param name="before">The first snapshot.</param>
    /// <param name="after">The second snapshot.</param>
    /// <param name="settings">The settings, with what is hidden.</param>
    /// <returns>The values, or null if one of the snapshots does not have the kind.</returns>
    public static HardwareChange? Find(HardwareType type, MachineSnapshot before, MachineSnapshot after, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(settings);
        if (type.Read(before, compare: true, settings.ShowSystemValues.IsOn) is not { WasRead: true } first || type.Read(after, compare: true, settings.ShowSystemValues.IsOn) is not { WasRead: true } second)
        {
            return null;
        }

        if (first.State == ReadState.Partial || second.State == ReadState.Partial)
        {
            return new(type.Name, [], []) { Incomplete = true };
        }

        var left = Values(first);
        var right = Values(second);
        var oldValues = new List<KeyValuePair<string, string>>();
        var newValues = new List<KeyValuePair<string, string>>();
        var labels = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in left.Keys.Union(right.Keys))
        {
            var a = left.GetValueOrDefault(key);
            var b = right.GetValueOrDefault(key);
            var label = (a ?? b)!.Label;
            var unique = label;
            for (var i = 2; !labels.Add(unique); i++)
            {
                unique = $"{label} ({i})";
            }

            // CompareView hides equal strings. Explain differences that ordinary rounding conceals.
            var expand = a?.Exact != null && b?.Exact != null && a.Text == b.Text && a.Exact != b.Exact;
            if (a != null)
            {
                oldValues.Add(KeyValuePair.Create(unique, a.Display(expand)));
            }

            if (b != null)
            {
                newValues.Add(KeyValuePair.Create(unique, b.Display(expand)));
            }
        }

        // Session keys identify live selections, not monitors/adapters across saved files. When twins
        // change and their public facts cannot identify which changed, do not claim a replacement.
        if (type.Type is SnapshotTypes.DesktopMonitors or SnapshotTypes.VideoControllers && !oldValues.SequenceEqual(newValues))
        {
            var models = first.Items.Concat(second.Items).Select(item => item.ReportedName).Distinct();
            foreach (var model in models)
            {
                var a = first.Items.Where(item => item.ReportedName == model).ToArray();
                var b = second.Items.Where(item => item.ReportedName == model).ToArray();
                if (Math.Max(a.Length, b.Length) > 1 && !Signatures(a).SequenceEqual(Signatures(b)))
                {
                    return new(type.Name, [], []) { Incomplete = true };
                }
            }
        }

        return new(type.Name, oldValues, newValues);

        IEnumerable<string> Signatures(HardwareItem[] items) => items.Select(item => string.Concat(item.Shared
            .Concat(settings.ShowSystemValues.IsOn ? item.SystemOnly : []).SelectMany(v =>
            {
                var text = settings.Show(v, type.Type);
                return new[] { v.Property, text == v.Value ? Mask(v.Exact ?? text) : text };
            }).Select(text => $"{text.Length}:{text}"))).Order(StringComparer.Ordinal);

        Dictionary<((string?, string?, int) Part, string Property, int Occurrence), Reading> Values(HardwareKind kind)
        {
            var result = new Dictionary<((string?, string?, int), string, int), Reading>();
            var counts = new Dictionary<((string?, string?, int), string), int>();
            foreach (var item in kind.Items)
            {
                var part = first.Items.Count > 1 || second.Items.Count > 1 ? Mask(item.Name) : string.Empty;
                var values = item.Shared.Concat(settings.ShowSystemValues.IsOn ? item.SystemOnly : []);
                if (item.SourceName is { } source)
                {
                    values = values.Prepend(source);
                }
                if (type.IsList)
                {
                    // Equal names can occur more than once, in any order.
                    values = values.OrderBy(value => settings.Show(value, type.Type), StringComparer.Ordinal);
                }

                foreach (var value in values)
                {
                    var label = Mask(value.Label);
                    var identity = (Part: type.IsList ? (null, label, 0) : part.Length == 0 ? default : item.SelectionKey, value.Property);
                    var count = counts[identity] = counts.GetValueOrDefault(identity) + 1;
                    var text = settings.Show(value, type.Type);
                    var exact = text == value.Value && value.Exact is { } raw ? Mask(raw) : null;
                    result.Add((identity.Part, value.Property, count), new(part.Length == 0 ? label : $"{label}, {part}", text, exact));
                }
            }

            return result;
        }

        string Mask(string text) => settings.HideIdentifiers.IsOn ? PrivateText.Mask(text) : text;
    }

    /// <summary>One visible field and its underlying reading.</summary>
    /// <param name="Label">The label on the screen.</param>
    /// <param name="Text">The formatted value.</param>
    /// <param name="Exact">The inputs before rounding, when available.</param>
    private sealed record Reading(string Label, string Text, string? Exact)
    {
        /// <summary>Shows the inputs only when the displayed values would otherwise look identical.</summary>
        /// <param name="expand">Whether the extra detail is needed.</param>
        /// <returns>The value to show.</returns>
        public string Display(bool expand) => expand && Exact != null ? $"{Text} ({Exact})" : Text;
    }
}
