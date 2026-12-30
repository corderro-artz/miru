using System.Globalization;
using System.Text.RegularExpressions;

namespace Vaporsoft.Miru.Naming;

/// <summary>Chooses device headings from public product fields without changing the reported values.</summary>
internal static partial class DeviceNames
{
    /// <summary>Names a processor, keeping any clock, edition or unconfirmed core count.</summary>
    /// <param name="part">The processor.</param>
    /// <param name="showsCoreCount">Whether this processor's core count is shown beside the heading.</param>
    /// <returns>The heading with its source.</returns>
    public static DisplayName For(ProcessorSnapshot part, bool showsCoreCount = false)
    {
        var name = Product(part.Name, nameof(part.Name));
        if (name.Text is null)
        {
            return name;
        }

        var match = ProcessorModel().Match(name.Text);
        if (!match.Success)
        {
            return name;
        }

        var cores = match.Groups["cores"];
        if (cores.Success && (!showsCoreCount || cores.Value != part.NumberOfCores?.ToString(CultureInfo.InvariantCulture)))
        {
            return name;
        }

        return name with { Text = match.Groups["model"].Value };
    }

    /// <summary>Names a graphics card from the controller or its video processor.</summary>
    /// <param name="part">The graphics card.</param>
    /// <returns>The heading with its source.</returns>
    public static DisplayName For(VideoControllerSnapshot part) => string.IsNullOrWhiteSpace(part.Name)
        ? Product(part.VideoProcessor, nameof(part.VideoProcessor))
        : Product(part.Name, nameof(part.Name));

    /// <summary>Names a network adapter from its name or product.</summary>
    /// <param name="part">The network adapter.</param>
    /// <returns>The heading with its source.</returns>
    public static DisplayName For(NetworkAdapterSnapshot part) => string.IsNullOrWhiteSpace(part.Name)
        ? Product(part.ProductName, nameof(part.ProductName))
        : Product(part.Name, nameof(part.Name));

    /// <summary>Keeps a sound device's supplied name, including any user-defined spelling.</summary>
    /// <param name="part">The sound device.</param>
    /// <returns>The heading with its source.</returns>
    public static DisplayName For(SoundDeviceSnapshot part) => string.IsNullOrWhiteSpace(part.Name)
        ? Plain(part.ProductName, nameof(part.ProductName))
        : Plain(part.Name, nameof(part.Name));

    /// <summary>Names a module by its public slot or bank.</summary>
    /// <param name="part">The reading from the platform.</param>
    /// <returns>The heading with its source.</returns>
    public static DisplayName For(PhysicalMemorySnapshot part)
    {
        var slot = Plain(part.DeviceLocator, nameof(part.DeviceLocator));
        if (slot.Text is not { } text)
        {
            return Plain(part.BankLabel, nameof(part.BankLabel));
        }

        return slot with { Text = Slot().Replace(text, "DIMM $1") };
    }

    /// <summary>Names a product without presenting known firmware placeholders as a model.</summary>
    /// <param name="part">The reading from the platform.</param>
    /// <returns>The heading with its source.</returns>
    public static DisplayName For(ComputerSystemProductSnapshot part) =>
        !string.IsNullOrWhiteSpace(part.Name) && !IsPlaceholder(nameof(part.Name), part.Name)
            ? Plain(part.Name, nameof(part.Name)) : Plain(part.Vendor, nameof(part.Vendor));

    /// <summary>Names a thermal sensor, translating only a known Linux kernel type.</summary>
    /// <param name="part">The reading from the platform.</param>
    /// <returns>The heading with its source.</returns>
    public static DisplayName For(ThermalZoneSnapshot part)
    {
        var name = Plain(part.InstanceName, nameof(part.InstanceName));
        return name.Text is { } text ? name with { Text = CpuZone().Replace(text, "CPU package (zone $1)") } : name;
    }

    /// <summary>Whether firmware supplied a known placeholder in this particular field.</summary>
    /// <param name="property">The source property.</param>
    /// <param name="text">The supplied value.</param>
    /// <returns>Whether the value is a known placeholder.</returns>
    public static bool IsPlaceholder(string property, string text) =>
        (property is "Model" or "Name" && text.Trim().Equals("System Product Name", StringComparison.OrdinalIgnoreCase)) || (property == "SystemFamily" && text.Trim().Equals("To be filled by O.E.M.", StringComparison.OrdinalIgnoreCase));

    /// <summary>Builds a display name without interpreting product punctuation.</summary>
    /// <param name="text">The supplied value.</param>
    /// <param name="property">The source property.</param>
    /// <returns>The name with its source.</returns>
    private static DisplayName Plain(string? text, string property) =>
        string.IsNullOrWhiteSpace(text) ? default : new(text.Trim(), property, text);

    [GeneratedRegex("^DIMM_([A-Za-z][0-9]+)$", RegexOptions.CultureInvariant)]
    private static partial Regex Slot();

    [GeneratedRegex(@"^thermal_zone([0-9]+) \(x86_pkg_temp\)$", RegexOptions.CultureInvariant)]
    private static partial Regex CpuZone();

    /// <summary>Compacts spacing and removes marks attached to recognized brands.</summary>
    /// <param name="value">The reported text.</param>
    /// <param name="property">The source property.</param>
    /// <returns>The heading or an empty result if the field is blank.</returns>
    private static DisplayName Product(string? value, string property)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return default;
        }

        var text = string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return new(BrandMarks().Replace(text, "$1"), property, value);
    }

    /// <summary>Matches only attached marks, preserving parenthesized model qualifiers.</summary>
    /// <returns>The brand pattern.</returns>
    [GeneratedRegex(@"\b(Intel|Core|Xeon|AMD|Ryzen|Radeon|NVIDIA|GeForce|Realtek|Qualcomm|Broadcom)(?:\(R\)|\(TM\)|®|™)+(?= |$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BrandMarks();

    /// <summary>Recognizes complete model strings with a redundant terminal processor description.</summary>
    /// <returns>The model and optional advertised core count.</returns>
    [GeneratedRegex(@"^(?<model>(?:[0-9]+(?:st|nd|rd|th) Gen )?Intel Core i[3579]-[0-9]{4,5}[A-Z]*|AMD Ryzen [3579] [0-9]{4}[A-Z0-9]*) (?:CPU|(?:(?<cores>[1-9][0-9]*)-Core )?Processor)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ProcessorModel();

    /// <summary>A heading and the public field from which it came.</summary>
    /// <param name="Text">The friendly heading.</param>
    /// <param name="Property">The exact property name.</param>
    /// <param name="Original">The unmodified field value.</param>
    internal readonly record struct DisplayName(string? Text, string? Property, string? Original);
}
