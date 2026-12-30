namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>A row that only informs.</summary>
/// <param name="title">The name of the value.</param>
/// <param name="value">The value.</param>
/// <param name="help">What the user should know about it.</param>
public class FactSetting(string title, string value, string help = "") : Setting(title, help, string.Empty)
{
    /// <summary>The value.</summary>
    public string Value { get; } = value;

    /// <inheritdoc />
    public override IEnumerable<string> Keywords => base.Keywords.Append(Value);
}
