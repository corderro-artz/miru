namespace Vaporsoft.Miru.Models;

/// <summary>A kind of hardware, such as memory, and every part of it that was found.</summary>
/// <param name="Id">The key of the kind.</param>
/// <param name="Group">The heading it is listed under.</param>
/// <param name="Glyph">The name of its glyph in the design system.</param>
/// <param name="Name">The name of the kind.</param>
/// <param name="Summary">The shortest useful answer, for lists.</param>
/// <param name="State">What came back.</param>
/// <param name="Message">Why there are no values, or which ones are missing.</param>
/// <param name="Items">The parts.</param>
/// <param name="Count">The number of parts that the system listed.</param>
/// <param name="Source">Where the system keeps the values.</param>
/// <param name="Milliseconds">How long the reading took, or null if there was none.</param>
/// <param name="ReadAt">When it was read, or null if it was not.</param>
public sealed record HardwareKind(
    string Id,
    string Group,
    string Glyph,
    string Name,
    string Summary,
    ReadState State,
    string Message,
    IReadOnlyList<HardwareItem> Items,
    int Count = 0,
    string Source = "",
    double? Milliseconds = null,
    DateTime? ReadAt = null)
{
    /// <summary>Whether the system answered, also when the answer is that there is none.</summary>
    public bool WasRead => State is ReadState.Complete or ReadState.Partial or ReadState.Empty;

    /// <summary>Whether administrator rights would show more.</summary>
    public bool NeedsAdministrator =>
        State == ReadState.Locked || (State == ReadState.Partial && Message.Contains("denied", StringComparison.OrdinalIgnoreCase));
}
