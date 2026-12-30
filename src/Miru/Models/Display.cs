using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Vaporsoft.Miru.Models;

/// <summary>Writes values the same way on every page. A value that the system does not give stays null.</summary>
public static partial class Display
{
    /// <summary>The units of a size, smallest first.</summary>
    private static readonly string[] SizeUnits = ["bytes", "KB", "MB", "GB", "TB", "PB"];

    /// <summary>The units of a speed, smallest first.</summary>
    private static readonly string[] SpeedUnits = ["b/s", "kb/s", "Mb/s", "Gb/s", "Tb/s"];

    /// <summary>The name of this system.</summary>
    public static string System { get; } = OperatingSystem.IsMacOS() ? "macOS" : OperatingSystem.IsLinux() ? "Linux" : "Windows";

    /// <summary>This system, for its mark in the design system.</summary>
    public static Platform Platform { get; } = OperatingSystem.IsMacOS() ? Platform.Mac : OperatingSystem.IsLinux() ? Platform.Linux : Platform.Windows;

    /// <summary>The architecture of this system, such as "x64".</summary>
    public static string Architecture { get; } = RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();

    /// <summary>The rights that Miru has. They explain why some values are missing.</summary>
    public static string Rights { get; } = Environment.IsPrivilegedProcess ? "Administrator" : "Standard user";

    /// <summary>Writes a share.</summary>
    /// <param name="value">The share, in percent.</param>
    /// <returns>Such as "9.4%".</returns>
    public static string? Percent(double? value) => value is null ? null : Write($"{value:0.#}%");

    /// <summary>Writes a share without decimals.</summary>
    /// <param name="value">The share, in percent.</param>
    /// <returns>Such as "9", or a dash if there is none.</returns>
    public static string Whole(double? value) => value is null ? "–" : Write($"{value:0}");

    /// <summary>Writes a size as the system counts it: 1 KB is 1,024 bytes.</summary>
    /// <param name="value">The size, in bytes.</param>
    /// <returns>Such as "241 MB" or "2.4 GB".</returns>
    public static string? Bytes(ulong? value) => Scale(value, 1024, SizeUnits);

    /// <summary>Writes a size as makers of disks count it: 1 KB is 1,000 bytes.</summary>
    /// <param name="value">The size, in bytes.</param>
    /// <returns>Such as "1 TB".</returns>
    public static string? DiskSize(ulong? value) => Scale(value, 1000, SizeUnits);

    /// <summary>Writes the speed of a connection. Windows gives the highest possible number when there is none.</summary>
    /// <param name="value">The speed, in bits per second.</param>
    /// <returns>Such as "2.5 Gb/s".</returns>
    public static string? Speed(ulong? value) => value >= long.MaxValue ? null : Scale(value, 1000, SpeedUnits);

    /// <summary>Writes a number.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Such as "4,410".</returns>
    public static string? Count(ulong? value) => value is null ? null : Write($"{value:N0}");

    /// <summary>Writes a number with its unit. Systems give 0 when they do not know it.</summary>
    /// <param name="value">The number.</param>
    /// <param name="unit">The unit.</param>
    /// <returns>Such as "4,501 MHz".</returns>
    public static string? Measure(ulong? value, string unit) => value is null or 0 ? null : Write($"{value:N0} {unit}");

    /// <summary>Writes a width in bits.</summary>
    /// <param name="value">The number of bits.</param>
    /// <returns>Such as "64-bit".</returns>
    public static string? Bits(ulong? value) => value is null or 0 ? null : Write($"{value}-bit");

    /// <summary>Writes a voltage.</summary>
    /// <param name="value">The voltage.</param>
    /// <param name="parts">How many of its unit make one volt.</param>
    /// <returns>Such as "1.35 V".</returns>
    public static string? Volts(ulong? value, double parts) => value is null or 0 ? null : Write($"{value / parts:0.##} V");

    /// <summary>Writes a time in minutes, with a sign.</summary>
    /// <param name="value">The minutes.</param>
    /// <returns>Such as "−360 min".</returns>
    public static string? Minutes(int? value) => value is null ? null : Write($"{value:0;−0} min");

    /// <summary>Writes the distance to UTC.</summary>
    /// <param name="value">The distance, in minutes.</param>
    /// <returns>Such as "UTC−6" or "UTC+5:30".</returns>
    public static string? Offset(int? value) => value is not { } minutes ? null
        : Write($"UTC{(minutes < 0 ? '−' : '+')}{Math.Abs(minutes) / 60}{(minutes % 60 == 0 ? string.Empty : Write($":{Math.Abs(minutes % 60):00}"))}");

    /// <summary>Writes a temperature.</summary>
    /// <param name="value">The temperature, in tenths of a kelvin.</param>
    /// <returns>Such as "54 °C".</returns>
    public static string? Celsius(uint? value) => value is null or 0 ? null : Write($"{(value / 10.0) - 273.15:0} °C");

    /// <summary>Writes a day.</summary>
    /// <param name="value">The day.</param>
    /// <returns>Such as "12 Jan 2024".</returns>
    public static string? Day(DateOnly? value) => value?.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>Writes the day of a moment.</summary>
    /// <param name="value">The moment.</param>
    /// <returns>Such as "12 Jan 2024".</returns>
    public static string? Day(DateTime? value) => value?.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>Writes a moment.</summary>
    /// <param name="value">The moment.</param>
    /// <returns>Such as "20 Dec 2026, 10:14".</returns>
    public static string? Moment(DateTime? value) => value?.ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Writes a recent moment, without the year.</summary>
    /// <param name="value">The moment.</param>
    /// <returns>Such as "20 Dec, 10:14".</returns>
    public static string? DayAndTime(DateTime? value) => value?.ToString("d MMM, HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Writes a time of the day.</summary>
    /// <param name="value">The moment.</param>
    /// <returns>Such as "14:32:08", or a dash if there is none.</returns>
    public static string Time(DateTime? value) => value?.ToString("HH:mm:ss", CultureInfo.InvariantCulture) ?? "–";

    /// <summary>Writes one of two words.</summary>
    /// <param name="value">The answer.</param>
    /// <param name="yes">The word for true.</param>
    /// <param name="no">The word for false.</param>
    /// <returns>The word.</returns>
    public static string? Either(bool? value, string yes = "Yes", string no = "No") => value is null ? null : value.Value ? yes : no;

    /// <summary>Writes a coded value in plain words. A code that means "unknown" is left out.</summary>
    /// <typeparam name="T">The enum.</typeparam>
    /// <param name="value">The code.</param>
    /// <returns>Such as "Power switch" for <c>PowerSwitch</c>.</returns>
    public static string? Words<T>(T? value)
        where T : struct, Enum => value?.ToString() switch
        {
            null or "Unknown" or "Unspecified" => null,
            var name => string.Join(' ', WordBreak().Split(name).Select((word, i) => i == 0 || word.All(char.IsUpper) ? word : word.ToLowerInvariant())),
        };

    /// <summary>Writes a coded value that is an abbreviation.</summary>
    /// <typeparam name="T">The enum.</typeparam>
    /// <param name="value">The code.</param>
    /// <returns>Such as "DDR5" for <c>Ddr5</c>.</returns>
    public static string? Capitals<T>(T? value)
        where T : struct, Enum => Words(value)?.ToUpperInvariant();

    /// <summary>Writes several texts after each other.</summary>
    /// <param name="parts">The texts. Those that are missing are left out.</param>
    /// <returns>Such as "16 cores, 32 threads".</returns>
    public static string? List(params IEnumerable<string?>? parts) => string.Join(", ", parts?.Where(part => !string.IsNullOrWhiteSpace(part)) ?? []);

    /// <summary>Finds where a new word starts in the name of a code.</summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex("(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordBreak();

    /// <summary>Writes a number with the largest unit that keeps it above one.</summary>
    /// <param name="value">The number.</param>
    /// <param name="step">How many of a unit make the next one.</param>
    /// <param name="units">The units, smallest first.</param>
    /// <returns>The number with its unit. It has a decimal only below 100.</returns>
    private static string? Scale(ulong? value, int step, string[] units)
    {
        if (value is null)
        {
            return null;
        }

        var (rest, unit) = ((double)value.Value, 0);
        while (rest >= step && unit < units.Length - 1)
        {
            (rest, unit) = (rest / step, unit + 1);
        }

        return rest < 99.95 ? Write($"{rest:0.#} {units[unit]}") : Write($"{rest:0} {units[unit]}");
    }

    /// <summary>Writes a text the same way in every country.</summary>
    /// <param name="text">The text with its values.</param>
    /// <returns>The finished text.</returns>
    private static string Write(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
