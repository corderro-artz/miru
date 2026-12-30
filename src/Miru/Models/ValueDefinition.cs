using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Vaporsoft.Miru.Models;

/// <summary>How the application shows one value of a snapshot.</summary>
/// <typeparam name="T">The snapshot type.</typeparam>
/// <param name="Label">The name in plain words.</param>
/// <param name="Read">Writes the value with its unit. It returns null if there is none.</param>
/// <param name="Systems">The systems that have the value, or null when all have it.</param>
/// <param name="Note">Where the value differs on another system.</param>
/// <param name="IsPrivate">Whether the value identifies the computer, such as a serial number.</param>
/// <param name="Source">The code of <paramref name="Read"/>, which the compiler fills in.</param>
public sealed record ValueDefinition<T>(
    string Label,
    Func<T, string?> Read,
    string? Systems = null,
    string? Note = null,
    bool IsPrivate = false,
    [CallerArgumentExpression(nameof(Read))] string Source = "")
{
    /// <summary>Properties used by the formatter, in order of first use.</summary>
    private readonly string[] _properties = Source.Split("x.").Skip(1)
        .Select(part => string.Concat(part.TakeWhile(char.IsLetterOrDigit))).Distinct(StringComparer.Ordinal).ToArray();

    /// <summary>The names of all contributing properties in the Akira library.</summary>
    public string Property => string.Join(", ", _properties);

    /// <summary>Reads the value.</summary>
    /// <param name="data">The snapshot.</param>
    /// <param name="compare">Whether to include the inputs before formatting.</param>
    /// <returns>The value, or null if the system does not give one.</returns>
    public HardwareValue? From(T data, bool compare = false) => Read(data)?.Trim() is { Length: > 0 } value
        ? new HardwareValue(Label, value, Property, Note, Systems, IsPrivate)
        {
            Exact = compare && !IsPrivate ? string.Join(", ", _properties.Select(name => ExactValue(name, data))) : null,
        }
        : null;

    /// <summary>The library's generated getters keep comparison compatible with Native AOT.</summary>
    private static readonly Dictionary<string, Func<object, object?>> Getters =
        AkiraJsonContext.Default.GetTypeInfo(typeof(T))!.Properties.ToDictionary(property => property.Name, property => property.Get!);

    /// <summary>Reads an input without rounding.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="data">The snapshot.</param>
    /// <returns>The exact value.</returns>
    private static string ExactValue(string name, T data) => Getters[JsonNamingPolicy.CamelCase.ConvertName(name)](data!) switch
    {
        null => "null",
        DateTime date => date.ToString("O", CultureInfo.InvariantCulture),
        string[] values => JsonSerializer.Serialize(values, typeof(string[]), AkiraJsonContext.Default),
        var value => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
    };
}
