namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>When snapshots are saved and how long they are kept, in words.</summary>
public static class SnapshotChoices
{
    /// <summary>The time between two snapshots. Without a time, Miru saves none.</summary>
    public static IReadOnlyDictionary<string, TimeSpan?> Schedules { get; } = new Dictionary<string, TimeSpan?>
    {
        ["Never"] = null,
        ["Every hour"] = TimeSpan.FromHours(1),
        ["Every day"] = TimeSpan.FromDays(1),
    };

    /// <summary>How long a snapshot is kept. Without a time, Miru keeps it.</summary>
    public static IReadOnlyDictionary<string, TimeSpan?> Lifetimes { get; } = new Dictionary<string, TimeSpan?>
    {
        ["1 day"] = TimeSpan.FromDays(1),
        ["7 days"] = TimeSpan.FromDays(7),
        ["30 days"] = TimeSpan.FromDays(30),
        ["Always"] = null,
    };
}
