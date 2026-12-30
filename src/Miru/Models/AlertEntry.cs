using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.Models;

/// <summary>Something Miru noticed.</summary>
/// <param name="kind">How important it is.</param>
/// <param name="title">What happened.</param>
/// <param name="detail">What it means.</param>
/// <param name="at">When Miru noticed it.</param>
public sealed partial class AlertEntry(StatusKind kind, string title, string detail, DateTime at) : ObservableObject
{
    /// <summary>How important it is.</summary>
    public StatusKind Kind { get; } = kind;

    /// <summary>What happened.</summary>
    public string Title { get; } = title;

    /// <summary>What it means.</summary>
    public string Detail { get; } = detail;

    /// <summary>When Miru noticed it.</summary>
    public DateTime At { get; } = at;

    /// <summary>Whether the user has seen it.</summary>
    [ObservableProperty]
    public partial bool IsRead { get; set; }
}
