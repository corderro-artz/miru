using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.Naming;
using Vaporsoft.Miru.ViewModels.Settings;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>One kind of hardware and its values.</summary>
public sealed partial class HardwarePage : NavItem
{
    /// <summary>What the page says when a later reading does not have the rights that the shown one had.</summary>
    private const string ReadBefore = "An administrator read these values. Read them again to update them.";

    /// <summary>How the kind is read.</summary>
    private readonly HardwareType _type;

    /// <summary>Reads some types with administrator rights.</summary>
    private readonly Func<SnapshotTypes, Task> _readAsAdministrator;

    /// <summary>Ignore clamping from the view while the host reconciles a changed inventory.</summary>
    private bool _refreshingParts;

    /// <summary>Creates the page.</summary>
    /// <param name="number">The number of the page, for its document id.</param>
    /// <param name="type">How the kind is read.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="readAsAdministrator">Reads some types with administrator rights.</param>
    public HardwarePage(int number, HardwareType type, AppSettings settings, Func<SnapshotTypes, Task> readAsAdministrator)
        : base(type.Group, type.Glyph, type.Name)
    {
        (_type, Settings, _readAsAdministrator, DocumentId, Kind) = (type, settings, readAsAdministrator, $"MI-HW-{number:00}", type.Waiting);
        foreach (var setting in new Setting[] { settings.ValueNames, settings.ShowSystemValues, settings.HideIdentifiers, settings.HideVariables, settings.OfferAdministrator })
        {
            setting.PropertyChanged += (_, _) => ShowValues();
        }
    }

    /// <summary>The hardware.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    [NotifyPropertyChangedFor(nameof(StatusTone))]
    [NotifyPropertyChangedFor(nameof(HasInventory))]
    [NotifyPropertyChangedFor(nameof(SidebarDetail))]
    [NotifyPropertyChangedFor(nameof(HasValues))]
    [NotifyPropertyChangedFor(nameof(HasLabels))]
    [NotifyPropertyChangedFor(nameof(HasProperties))]
    [NotifyPropertyChangedFor(nameof(HasList))]
    [NotifyPropertyChangedFor(nameof(HasTable))]
    [NotifyPropertyChangedFor(nameof(HasGap))]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    [NotifyPropertyChangedFor(nameof(EmptyKanji))]
    [NotifyPropertyChangedFor(nameof(EmptyTitle))]
    public partial HardwareKind Kind { get; private set; }

    /// <summary>The settings.</summary>
    public AppSettings Settings { get; }

    /// <summary>The document id.</summary>
    public string DocumentId { get; }

    /// <summary>The names of the parts.</summary>
    public LiveList<string> Parts { get; } = [];

    /// <summary>The name of the part whose values are shown, or null when there is none.</summary>
    [ObservableProperty]
    public partial string? Part { get; set; }

    /// <summary>Whether this kind is a collection inspected one object at a time.</summary>
    public bool IsInventory => _type.IsCollection && !IsList;

    /// <summary>Whether the collection has a real device to inspect.</summary>
    public bool HasInventory => IsInventory && HasValues;

    /// <summary>Lets an attached view recover focus before a device selector disappears.</summary>
    public event EventHandler? InventoryClearing;

    /// <summary>Selected inventory index; the stable identity remains on the underlying item.</summary>
    public int SelectedIndex
    {
        get => Part is null ? -1 : Parts.IndexOf(Part);
        set
        {
            if (!_refreshingParts && value >= 0 && value < Parts.Count && value != SelectedIndex)
            {
                Part = Parts[value];
            }
        }
    }

    /// <summary>Visible title of the selected device, or the reason it is absent.</summary>
    public string CardTitle => Part is null ? Status : Settings.HideIdentifiers.IsOn ? PrivateText.Mask(Part) : Part;

    /// <inheritdoc />
    public override string SidebarDetail => Kind.WasRead && (Kind.Count > 0 || Kind.State == ReadState.Empty)
        ? Kind.Count == 1 ? "1 item" : $"{Kind.Count} items" : Status;

    /// <summary>Short public facts about the selected device, independent of detail-table naming.</summary>
    public LiveList<ValueRow> CardFacts { get; } = [];

    /// <summary>The values that every system has.</summary>
    public LiveList<ValueRow> Shared { get; } = [];

    /// <summary>The values that only some systems have, in the order of those systems.</summary>
    public LiveList<ValueRow> SystemOnly { get; } = [];

    /// <summary>All values that are shown, for a table.</summary>
    public LiveList<ValueRow> Rows { get; } = [];

    /// <summary>Whether there is more than one part to choose from.</summary>
    public bool HasChoice => Parts.Count > 1;

    /// <summary>Whether there are values to show.</summary>
    public bool HasValues => Kind.Items.Count > 0;

    /// <summary>Whether there are values, but not all.</summary>
    public bool HasGap => Kind.State == ReadState.Partial;

    /// <summary>Whether the user should know that something went wrong.</summary>
    public bool HasProblem => Kind.State is ReadState.Partial or ReadState.Locked or ReadState.Failed;

    /// <summary>Whether the page is one long list.</summary>
    public bool IsList => _type.IsList;

    /// <summary>Whether there are values, and they have labels.</summary>
    public bool HasLabels => HasValues && !IsList && !UsesProperties;

    /// <summary>Whether there are values, and they have the names of their properties.</summary>
    public bool HasProperties => HasValues && !IsList && UsesProperties;

    /// <summary>Whether there is one long list with names from the system.</summary>
    public bool HasList => HasValues && IsList;

    /// <summary>Whether a table gets the height that is left on the page.</summary>
    public bool HasTable => HasProperties || HasList;

    /// <summary>Whether the page offers administrator rights.</summary>
    public bool OffersAdministrator => (Kind.NeedsAdministrator || Kind.Message == ReadBefore) && Settings.OfferAdministrator.IsOn;

    /// <summary>What came back, in words.</summary>
    public string Status => Kind.State switch
    {
        ReadState.Waiting => "Reading…",
        ReadState.Off => "Turned off",
        ReadState.Complete => "Complete",
        ReadState.Partial => "Incomplete",
        ReadState.Locked => "Not allowed",
        ReadState.Failed => "Failed",
        ReadState.Unsupported => "Not supported",
        _ => "Nothing found",
    };

    /// <summary>Separates a successful read from a warning, failed read, or neutral unavailable state.</summary>
    public StatusKind StatusTone => Kind.State switch
    {
        ReadState.Complete => StatusKind.Ok,
        ReadState.Partial or ReadState.Locked => StatusKind.Warn,
        ReadState.Failed => StatusKind.Danger,
        _ => StatusKind.Neutral,
    };

    /// <summary>The kanji for a page without values.</summary>
    public string EmptyKanji => HasProblem ? "断" : "迷";

    /// <summary>The title for a page without values.</summary>
    public string EmptyTitle => Kind.State switch
    {
        ReadState.Waiting => "Reading…",
        ReadState.Off => "Turned off",
        ReadState.Locked => "Needs administrator rights",
        ReadState.Failed => "The reading failed",
        ReadState.Unsupported => "Not supported on this system",
        _ => "Nothing to show",
    };

    /// <summary>Whether there are values that only some systems have.</summary>
    public bool HasSystemOnly => SystemOnly.Count > 0;

    /// <summary>What the user should know about the values that only some systems have.</summary>
    public string SystemNote => HasSystemOnly ? "A system without these values leaves them out. Miru never fills them in."
        : Settings.ShowSystemValues.IsOn ? "Every value here exists on all three systems."
        : "Turned off in Settings, under This system.";

    /// <summary>Whether values have the names that the Akira library uses.</summary>
    private bool UsesProperties => Settings.ValueNames.Selected == "Properties";

    /// <inheritdoc />
    protected override IEnumerable<string> Keywords => Kind.Items
        .SelectMany(item => item.Shared.Concat(Settings.ShowSystemValues.IsOn ? item.SystemOnly : [])
            .SelectMany(value => new[] { value.Label, value.Property, value.IsPrivate ? string.Empty : value.Value })
            .Prepend(item.SourceName?.Value ?? string.Empty).Prepend(item.Name))
        .Prepend(Kind.Source).Select(PrivateText.Mask);

    /// <summary>Shows a new reading.</summary>
    /// <param name="next">What was read now. Without this kind, the page stays as it is.</param>
    public void Show(MachineSnapshot next)
    {
        var isOn = Settings.Types.HasFlag(_type.Type);
        var kind = !isOn ? _type.Off : _type.Read(next, compare: false, Settings.ShowSystemValues.IsOn) ?? (Kind.State == ReadState.Off ? _type.Waiting : null);
        if (kind is null)
        {
            return;
        }

        var previous = Kind.Items.FirstOrDefault(item => item.Name == Part)?.SelectionKey;
        var reading = kind.NeedsAdministrator && HasValues && !Kind.NeedsAdministrator ? Kind with { State = ReadState.Partial, Message = ReadBefore } : kind;
        if (HasInventory && reading.Items.Count == 0)
        {
            InventoryClearing?.Invoke(this, EventArgs.Empty);
        }

        Kind = reading;
        Summary = Kind.Summary;
        _refreshingParts = true;
        try
        {
            Parts.Show(Kind.Items.Select(item => item.Name));
            Part = Kind.Items.FirstOrDefault(item => item.SelectionKey == previous)?.Name ?? Parts.FirstOrDefault();
        }
        finally
        {
            _refreshingParts = false;
        }
        OnPropertyChanged(nameof(HasChoice));
        ShowValues();
    }

    /// <summary>Shows the values of another part. A list on the screen briefly has no choice while its parts change.</summary>
    /// <param name="value">The name of the part.</param>
    partial void OnPartChanged(string? value) => ShowValues();

    /// <summary>Reads this kind with administrator rights.</summary>
    /// <returns>A task that ends when it is shown.</returns>
    [RelayCommand]
    private Task ReadAsAdministratorAsync() => _readAsAdministrator(_type.Type);

    /// <summary>Shows the values, as the settings ask.</summary>
    private void ShowValues()
    {
        var item = Kind.Items.FirstOrDefault(item => item.Name == Part);
        CardFacts.Show(CardPreview.Read(Kind.Id, _type.Type, item, Settings));
        OnPropertyChanged(nameof(CardTitle));
        OnPropertyChanged(nameof(SelectedIndex));
        IEnumerable<HardwareValue> sharedValues = item?.Shared ?? [];
        IEnumerable<HardwareValue> systemValues = Settings.ShowSystemValues.IsOn ? item?.SystemOnly ?? [] : [];
        if (item != null && !UsesProperties && !IsList)
        {
            sharedValues = NameVisibility.Labels(_type.Type, item, sharedValues, HasChoice);
            systemValues = NameVisibility.Labels(_type.Type, item, systemValues, HasChoice);
        }

        var shared = sharedValues.Select(Row);
        if (item?.SourceName is { } source)
        {
            if (UsesProperties)
            {
                shared = shared.Prepend(Row(source));
            }
            else if (!HasChoice)
            {
                shared = shared.Prepend(new ValueRow(source.Label, item.Name));
            }
        }

        Shared.Show(shared);
        SystemOnly.Show(systemValues.GroupBy(value => value.Systems)
            .SelectMany(group => group.Select(value => Row(value) with { Group = group.Key == "Windows" ? "Windows only" : group.Key })));
        Rows.Show(Shared.Concat(SystemOnly));
        OnPropertyChanged(nameof(HasLabels));
        OnPropertyChanged(nameof(HasProperties));
        OnPropertyChanged(nameof(HasTable));
        OnPropertyChanged(nameof(HasSystemOnly));
        OnPropertyChanged(nameof(SystemNote));
        OnPropertyChanged(nameof(OffersAdministrator));
    }

    /// <summary>Applies the settings to a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The row to show.</returns>
    private ValueRow Row(HardwareValue value) =>
        new(UsesProperties && !IsList ? value.Property : value.Label, Settings.Show(value, _type.Type), value.Note);
}
