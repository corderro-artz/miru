using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>A category of snapshots: which types are read, and how often.</summary>
public sealed partial class ReadingSetting : Setting
{
    /// <summary>The interval that Miru starts with.</summary>
    private readonly string _defaultInterval;

    /// <summary>Whether all types are being changed together. Then the category tells about it once.</summary>
    private bool _isChanging;

    /// <summary>Creates a category.</summary>
    /// <param name="title">The name of the category, also in the settings file.</param>
    /// <param name="interval">The interval that Miru starts with.</param>
    /// <param name="types">The types in it.</param>
    public ReadingSetting(string title, string interval, params IReadOnlyList<ReadingType> types)
        : base(title, string.Join(", ", types.Select(type => type.Name)), title)
    {
        (Types, _defaultInterval, Interval) = (types, interval, interval);
        foreach (var type in types)
        {
            type.PropertyChanged += (_, _) => TellChange();
        }
    }

    /// <summary>The types in the category.</summary>
    public IReadOnlyList<ReadingType> Types { get; }

    /// <summary>The types in the category, also those that are turned off.</summary>
    public SnapshotTypes AllTypes => Types.Aggregate(SnapshotTypes.None, (all, type) => all | type.Type);

    /// <summary>How often a category can be read.</summary>
    public IReadOnlyList<string> Intervals { get; } = Settings.Intervals.All;

    /// <summary>How often this category is read.</summary>
    [ObservableProperty]
    public partial string Interval { get; set; }

    /// <summary>Whether the types are shown.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>Whether all types are read, or null when only some are.</summary>
    public bool? IsOn
    {
        get => OnCount == Types.Count ? true : OnCount == 0 ? false : null;
        set
        {
            _isChanging = true;
            foreach (var type in Types)
            {
                type.IsOn = value ?? type.Default;
            }

            _isChanging = false;
            TellChange();
        }
    }

    /// <summary>How many types are read.</summary>
    public int OnCount => Types.Count(type => type.IsOn);

    /// <summary>Whether any type is read.</summary>
    public bool IsRead => OnCount > 0;

    /// <summary>How many types are read, in words.</summary>
    public string Count => $"{OnCount} of {Types.Count}";

    /// <inheritdoc />
    public override void Reset()
    {
        IsOn = null;
        Interval = _defaultInterval;
    }

    /// <inheritdoc />
    public override JsonNode? Save()
    {
        var saved = new JsonObject();
        if (Interval != _defaultInterval)
        {
            saved[nameof(Interval)] = Interval;
        }

        if (Types.Where(type => type.IsOn != type.Default).ToList() is { Count: > 0 } changed)
        {
            saved[nameof(Types)] = new JsonObject(changed.Select(type => KeyValuePair.Create<string, JsonNode?>($"{type.Type}", type.IsOn)));
        }

        return saved.Count == 0 ? null : saved;
    }

    /// <inheritdoc />
    public override void Load(JsonNode saved)
    {
        var values = saved as JsonObject;
        var types = values?[nameof(Types)] as JsonObject;
        Interval = Read(values?[nameof(Interval)], Intervals, Interval);
        foreach (var type in Types)
        {
            type.IsOn = Read(types?[$"{type.Type}"], type.IsOn);
        }
    }

    /// <summary>Tells that other types are read.</summary>
    private void TellChange()
    {
        if (!_isChanging)
        {
            OnPropertyChanged(nameof(IsOn));
            OnPropertyChanged(nameof(Count));
            OnPropertyChanged(nameof(IsRead));
        }
    }
}
