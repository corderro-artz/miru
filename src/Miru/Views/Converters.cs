using Avalonia.Data.Converters;
using Vaporsoft.Miru.Models;

namespace Vaporsoft.Miru.Views;

/// <summary>The converters that the views use.</summary>
public static class Converters
{
    /// <summary>Writes a share, such as "9.4%".</summary>
    public static readonly IValueConverter Percent = new FuncValueConverter<double?, string?>(Display.Percent);

    /// <summary>Writes a share without decimals, such as "9%", or a dash.</summary>
    public static readonly IValueConverter Whole =
        new FuncValueConverter<double?, string>(value => value is null ? Display.Whole(value) : $"{Display.Whole(value)}%");

    /// <summary>Writes a size, such as "2.4 GB".</summary>
    public static readonly IValueConverter Bytes = new FuncValueConverter<ulong?, string?>(Display.Bytes);

    /// <summary>Writes a number, such as "4,410".</summary>
    public static readonly IValueConverter Count = new FuncValueConverter<uint?, string?>(value => Display.Count(value));

    /// <summary>Writes how many values there are, such as "12 values".</summary>
    public static readonly IValueConverter Values = new FuncValueConverter<int, string>(count => count == 1 ? "1 value" : $"{count} values");

    /// <summary>Writes a moment, such as "20 Dec, 10:14".</summary>
    public static readonly IValueConverter DayAndTime = new FuncValueConverter<DateTime?, string?>(Display.DayAndTime);

    /// <summary>Writes a time, such as "14:32:08", or a dash.</summary>
    public static readonly IValueConverter Time = new FuncValueConverter<DateTime?, string>(Display.Time);

    /// <summary>Writes when something was read, such as "Read at 14:32:08".</summary>
    public static readonly IValueConverter ReadAt = new FuncValueConverter<DateTime?, string>(at => $"Read at {Display.Time(at)}");

    /// <summary>Writes how long a reading took, such as "12 ms", or a dash.</summary>
    public static readonly IValueConverter Milliseconds =
        new FuncValueConverter<double?, string>(value => value is null ? Display.Whole(value) : $"{Display.Whole(value)} ms");

    /// <summary>Writes a text, or a dash if there is none.</summary>
    public static readonly IValueConverter OrDash = new FuncValueConverter<string?, string>(text => string.IsNullOrEmpty(text) ? "–" : text);
}
