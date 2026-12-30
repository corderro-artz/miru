namespace Vaporsoft.Miru.ViewModels;

/// <summary>A row of a sheet.</summary>
/// <param name="Name">The label or property name.</param>
/// <param name="Value">The value.</param>
/// <param name="Note">Where the value differs on another system.</param>
/// <param name="Group">The systems that have the value, or null if every system has it.</param>
public sealed record ValueRow(string Name, string Value, string? Note = null, string? Group = null);
