namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>How often Miru can read, in words.</summary>
public static class Intervals
{
    /// <summary>The words and their lengths. Without a length, Miru reads once.</summary>
    private static readonly Dictionary<string, TimeSpan?> Lengths = new()
    {
        ["Every second"] = TimeSpan.FromSeconds(1),
        ["Every 2 seconds"] = TimeSpan.FromSeconds(2),
        ["Every 5 seconds"] = TimeSpan.FromSeconds(5),
        ["Every 10 seconds"] = TimeSpan.FromSeconds(10),
        ["Every 30 seconds"] = TimeSpan.FromSeconds(30),
        ["Every minute"] = TimeSpan.FromMinutes(1),
        ["Every hour"] = TimeSpan.FromHours(1),
        ["Once at the start"] = null,
    };

    /// <summary>The intervals for a category.</summary>
    public static IReadOnlyList<string> All { get; } = [.. Lengths.Keys];

    /// <summary>The intervals for the load, which is only useful when it is recent.</summary>
    public static IReadOnlyList<string> ForLoad { get; } = [.. All.Take(3)];

    /// <summary>The shortest intervals on battery to choose from.</summary>
    public static IReadOnlyList<string> OnBattery { get; } = [.. All.Skip(3).Take(3)];

    /// <summary>Finds the longer one of two intervals. Reading once is the longest.</summary>
    /// <param name="one">An interval in words.</param>
    /// <param name="other">Another interval in words.</param>
    /// <returns>The longer one.</returns>
    public static string Longer(string one, string other) => Length(one) < Length(other) ? other : one;

    /// <summary>Finds the length of an interval.</summary>
    /// <param name="interval">The interval in words.</param>
    /// <returns>The length, or null to read once.</returns>
    public static TimeSpan? Length(string interval) => Lengths[interval];
}
