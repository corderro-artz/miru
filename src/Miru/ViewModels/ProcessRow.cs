using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>A running process. It stays the same object for as long as the process runs.</summary>
/// <param name="process">The first reading.</param>
public sealed partial class ProcessRow(ProcessSnapshot process) : ObservableObject
{
    /// <summary>The latest reading.</summary>
    [ObservableProperty]
    public partial ProcessSnapshot Process { get; private set; } = process;

    /// <summary>The share of all processors that it used since the reading before, in percent. It needs two readings.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LoadText))]
    public partial double? Load { get; private set; }

    /// <summary>A display value separate from the numeric sort key. Missing is not zero.</summary>
    public string LoadText => Models.Display.Percent(Load) ?? "—";

    /// <summary>The program file, or null if the system does not show it.</summary>
    public string? Path { get; private set; } = process?.ExecutablePath;

    /// <summary>The command line, or null if it is hidden.</summary>
    public string? CommandLine { get; private set; } = process?.CommandLine;

    /// <summary>What tells two processes apart. The system uses a number again after its process ended.</summary>
    /// <param name="process">The process.</param>
    /// <returns>The number and the start.</returns>
    public static (uint? Id, DateTime? Started) Key(ProcessSnapshot process) => (process?.ProcessId, process?.CreationDate);

    /// <summary>Checks whether an entry is a process. Windows also lists the idle time of the processor.</summary>
    /// <param name="process">The entry.</param>
    /// <returns>Whether it is a process.</returns>
    public static bool IsProcess(ProcessSnapshot process) => process is not { ProcessId: 0, Name: "System Idle Process" };

    /// <summary>Shows a new reading of the same process.</summary>
    /// <param name="next">The reading.</param>
    /// <param name="elapsed">The time since the reading before.</param>
    public void Show(ProcessSnapshot next, TimeSpan elapsed)
    {
        ArgumentNullException.ThrowIfNull(next);
        var used = (double?)Time(next) - Time(Process);
        Load = elapsed > TimeSpan.Zero && used >= 0 ? Math.Min(100, 100 * used.Value / elapsed.Ticks / Environment.ProcessorCount) : null;
        (Process, Path, CommandLine) = (next, next.ExecutablePath ?? Path, next.CommandLine ?? CommandLine);

        // The system counts in the same unit as a TimeSpan.
        static ulong? Time(ProcessSnapshot process) => process.KernelModeTime + process.UserModeTime;
    }
}
