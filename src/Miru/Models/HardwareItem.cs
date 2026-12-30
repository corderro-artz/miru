namespace Vaporsoft.Miru.Models;

/// <summary>One part, such as a memory module.</summary>
/// <param name="Name">The name of the part.</param>
/// <param name="Shared">The values that every system has.</param>
/// <param name="SystemOnly">The values that only some systems have.</param>
public sealed record HardwareItem(
    string Name, IReadOnlyList<HardwareValue> Shared, IReadOnlyList<HardwareValue> SystemOnly)
{
    /// <summary>A selection key independent of the displayed heading. It is scoped to this hardware kind.</summary>
    internal (string? Location, string? Source, int Occurrence) SelectionKey { get; init; }

    /// <summary>The masked provider model before display cleanup. A replacement can reuse the same public slot.</summary>
    internal string? ReportedName { get; init; }

    /// <summary>The original name for search and Properties when only the heading contains it.</summary>
    internal HardwareValue? SourceName { get; init; }
}
