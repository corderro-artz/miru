namespace Vaporsoft.Miru.Models;

/// <summary>One value of a part.</summary>
/// <param name="Label">The name in plain words.</param>
/// <param name="Value">The value with its unit.</param>
/// <param name="Property">The name of the property in the Akira library.</param>
/// <param name="Note">Where the value differs on another system.</param>
/// <param name="Systems">The systems that have the value, or null when all have it.</param>
/// <param name="IsPrivate">Whether the value identifies the computer, such as a serial number.</param>
public sealed record HardwareValue(
    string Label, string Value, string Property, string? Note = null, string? Systems = null, bool IsPrivate = false)
{
    /// <summary>Underlying values before rounding, used only during comparison.</summary>
    internal string? Exact { get; init; }
}
