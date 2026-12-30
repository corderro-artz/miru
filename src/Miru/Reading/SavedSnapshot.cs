using System.Globalization;

namespace Vaporsoft.Miru.Reading;

/// <summary>A snapshot in the folder.</summary>
/// <param name="Path">The path of the file.</param>
/// <param name="At">When it was saved.</param>
public sealed record SavedSnapshot(string Path, DateTimeOffset At)
{
    /// <summary>Which save this was when several snapshots were taken in the same second.</summary>
    public int Sequence { get; init; } = 1;

    /// <summary>Whether this is a read-only snapshot from the earlier Akira desktop app.</summary>
    public bool IsLegacy { get; init; }

    /// <summary>When it was saved, in UTC, with a number for repeated saves.</summary>
    public string Name => At.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
        + (Sequence == 1 ? string.Empty : $" ({Sequence})")
        + (IsLegacy ? " · Akira" : string.Empty);
}
