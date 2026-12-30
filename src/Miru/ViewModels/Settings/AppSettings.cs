using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia;
using Vaporsoft.Miru.Models;
using Vaporsoft.Miru.Reading;

namespace Vaporsoft.Miru.ViewModels.Settings;

/// <summary>Every setting, and the pages that show them. A new setting is one property and one entry on a page. It is then saved too.</summary>
public sealed class AppSettings
{
    /// <summary>Creates the settings with the values that Miru starts with.</summary>
    /// <param name="snapshots">The folder for snapshots, or null for the one of the user who is signed in.</param>
    public AppSettings(string? snapshots = null)
    {
        SnapshotPath = new("Folder", snapshots ?? SnapshotFolder.StandardPath, nameof(SnapshotPath));
        Pages =
        [
            new(1, "Reading", "list-checks", "What is read",
                "Choose what Miru reads and how often. Reading less often uses less of the processor.",
                () => $"{Readings.Sum(reading => reading.OnCount)} of {Readings.Sum(reading => reading.Types.Count)}",
                new SettingsSection(1, "Load", "The chart, the quick view and the pinned readings.", LoadInterval),
                new SettingsSection(2, "Categories", "Open a category to choose its types one by one.", [.. Readings])),
            new(2, "Reading", "window", "This system",
                "Windows, Linux and macOS don’t give the same values. Choose how Miru shows the difference.",
                () => Display.System,
                new SettingsSection(1, "Values", string.Empty, ValueNames, ShowSystemValues),
                new SettingsSection(2, "Administrator rights", $"{Display.System} keeps these values from standard users.",
                    [OfferAdministrator, .. ProtectedValues()])),
            new(3, "Records", "bell", "Alerts",
                "Choose what Miru tells you about while it runs in the background.",
                () => $"{Alerts.Count(alert => alert is LimitSetting { IsOn: true } or SwitchSetting { IsOn: true })} on",
                new SettingsSection(1, "Limits", "An alert is sent when a value stays above its limit.", ProcessorLimit, MemoryLimit, VolumeLimit),
                new SettingsSection(2, "Changes", string.Empty, HardwareChanges, NetworkChanges),
                new SettingsSection(3, "Delivery", string.Empty, AlertDelivery)),
            new(4, "Records", "save", "Snapshots",
                "A snapshot is a file with everything Miru read at one moment.",
                () => KeepSnapshots.Selected,
                new SettingsSection(1, "Schedule", string.Empty, SaveSnapshots, KeepSnapshots),
                new SettingsSection(2, "Files", "Snapshots stay on this computer.",
                    SnapshotPath,
                    new FactSetting("Format", "JSON"))),
            new(5, "Records", "shield-lock", "Privacy",
                "These values can identify you or this computer. Hidden values also stay out of snapshots.",
                () => $"{Hidden.Count(setting => setting.IsOn)} hidden",
                new SettingsSection(1, "Hidden values", "Miru shows “Hidden” in their place.", [.. Hidden])),
            new(6, "Application", "power", "Background",
                "Choose what Miru does when its window is closed.",
                () => RunInTray.IsOn ? "On" : "Off",
                new SettingsSection(1, "Tray", string.Empty, RunInTray, StartAtSignIn),
                new SettingsSection(2, "Battery", string.Empty, SlowOnBattery, BatteryInterval)),
            new(7, "Application", "sun", "Appearance",
                "Choose how Miru looks and where it opens.",
                () => Theme.Selected,
                new SettingsSection(1, "Look", string.Empty, Theme),
                new SettingsSection(2, "Window", string.Empty, StartPage)),
            new(8, "Application", "info", "About",
                "The versions in use.",
                () => Version(typeof(AppSettings)),
                new SettingsSection(1, "Versions", "Give these when you report a problem.",
                    new FactSetting("Miru", Version(typeof(AppSettings))),
                    new FactSetting("Akira library", Version(typeof(MachineSnapshot)), "Powered by Akira"),
                    new FactSetting("Vaporsoft design system", typeof(AppSettings).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                        .FirstOrDefault(attribute => attribute.Key == "DesignSystemPackageVersion")?.Value ?? Version(typeof(VsWindowFrame))),
                    new FactSetting("Avalonia", Version(typeof(AvaloniaObject))),
                    new FactSetting(".NET", Environment.Version.ToString(), RuntimeInformation.RuntimeIdentifier)),
                new SettingsSection(2, "Fonts", "All under the SIL Open Font License 1.1.",
                    new FactSetting("Titles", "Michroma, Space Grotesk"),
                    new FactSetting("Text", "Inter"),
                    new FactSetting("Values", "JetBrains Mono"),
                    new FactSetting("Kanji", "Noto Sans JP"))),
        ];
    }

    /// <summary>The pages, in groups.</summary>
    public IReadOnlyList<SettingsPage> Pages { get; }

    /// <summary>Every setting that the user can change.</summary>
    public IEnumerable<Setting> All => Pages.SelectMany(page => page.Sections).SelectMany(section => section.Settings).Where(setting => setting.Key.Length > 0);

    /// <summary>How often the load is read.</summary>
    public ChoiceSetting LoadInterval { get; } =
        new("Read the load", "It needs the types Processors and Operating system.", Intervals.ForLoad, "Every second");

    /// <summary>What is read, by category. The categories are those of the Akira library.</summary>
    public IReadOnlyList<ReadingSetting> Readings { get; } =
    [
        new("Hardware", "Every hour",
            new("Computer", SnapshotTypes.ComputerSystem),
            new("Product", SnapshotTypes.ComputerSystemProduct),
            new("Base board", SnapshotTypes.BaseBoard),
            new("BIOS", SnapshotTypes.Bios),
            new("Processors", SnapshotTypes.Processors),
            new("Memory", SnapshotTypes.PhysicalMemory),
            new("Graphics", SnapshotTypes.VideoControllers)),
        new("Sensors", "Every 5 seconds",
            new("Temperatures", SnapshotTypes.ThermalZones),
            new("Fans", SnapshotTypes.Fans),
            new("Batteries", SnapshotTypes.Batteries)),
        new("Storage", "Every minute",
            new("Disk drives", SnapshotTypes.DiskDrives),
            new("Partitions", SnapshotTypes.DiskPartitions),
            new("Logical disks", SnapshotTypes.LogicalDisks),
            new("Volumes", SnapshotTypes.Volumes)),
        new("Network", "Every minute",
            new("Adapters", SnapshotTypes.NetworkAdapters),
            new("Addresses", SnapshotTypes.NetworkAdapterConfigurations)),
        new("Peripherals", "Every hour",
            new("Displays", SnapshotTypes.DesktopMonitors),
            new("Printers", SnapshotTypes.Printers),
            new("Sound", SnapshotTypes.SoundDevices)),
        new("System", "Every minute",
            new("Operating system", SnapshotTypes.OperatingSystem),
            new("Time zone", SnapshotTypes.TimeZone),
            new("User accounts", SnapshotTypes.UserAccounts),
            new("Variables", SnapshotTypes.EnvironmentVariables, isOn: false)),
        new("Software", "Every 5 seconds",
            new("Processes", SnapshotTypes.Processes),
            new("Services", SnapshotTypes.Services),
            new("Startup items", SnapshotTypes.StartupCommands)),
    ];

    /// <summary>The types that are turned on.</summary>
    public SnapshotTypes Types => Readings.SelectMany(reading => reading.Types).Where(type => type.IsOn).Aggregate(SnapshotTypes.None, (all, type) => all | type.Type);

    /// <summary>Whether values carry labels or the property names of the library.</summary>
    public ChoiceSetting ValueNames { get; } =
        new("Name values by", "Properties are the names in the Akira library.", ["Labels", "Properties"], "Labels");

    /// <summary>Whether values that only some systems have are shown.</summary>
    public SwitchSetting ShowSystemValues { get; } =
        new("Show values that depend on the system", "They stay apart from the values that every system has.", true);

    /// <summary>Whether Miru offers to read as administrator.</summary>
    public SwitchSetting OfferAdministrator { get; } =
        new("Offer to read as administrator", $"{Display.System} asks you each time.", true);

    /// <summary>The alert for the processor.</summary>
    public LimitSetting ProcessorLimit { get; } = new("Processor load", "For longer than one minute.", 90, true);

    /// <summary>The alert for memory.</summary>
    public LimitSetting MemoryLimit { get; } = new("Memory in use", "For longer than one minute.", 90, false);

    /// <summary>The alert for volumes.</summary>
    public LimitSetting VolumeLimit { get; } = new("Space used on a volume", "Any local volume.", 85, true);

    /// <summary>The alert for hardware that comes and goes.</summary>
    public SwitchSetting HardwareChanges { get; } = new("Hardware is added or removed", "Such as a disk on USB.", true);

    /// <summary>The alert for the network.</summary>
    public SwitchSetting NetworkChanges { get; } = new("A network connects or disconnects", "Wired and wireless.", true);

    /// <summary>Where alerts appear.</summary>
    public ChoiceSetting AlertDelivery { get; } =
        new("Show alerts", "Miru always lists them under the bell.", ["As notifications", "Only in Miru"], "As notifications");

    /// <summary>When snapshots are saved.</summary>
    public ChoiceSetting SaveSnapshots { get; } =
        new("Save a snapshot", "Miru saves it while it runs.", [.. SnapshotChoices.Schedules.Keys], "Every day");

    /// <summary>How long snapshots are kept.</summary>
    public ChoiceSetting KeepSnapshots { get; } =
        new("Keep snapshots for", "Miru removes its own older snapshots. Akira files stay in place.", [.. SnapshotChoices.Lifetimes.Keys], "7 days");

    /// <summary>Where snapshots are saved.</summary>
    public FolderSetting SnapshotPath { get; }

    /// <summary>Whether numbers that identify the computer are hidden.</summary>
    public SwitchSetting HideIdentifiers { get; } =
        new("Hide serial numbers and hardware addresses", "They identify this computer.", true);

    /// <summary>Whether process command lines are hidden.</summary>
    public SwitchSetting HideCommandLines { get; } =
        new("Hide process command lines", "Startup commands and service paths can still appear in snapshots.", true);

    /// <summary>Whether environment variables are hidden.</summary>
    public SwitchSetting HideVariables { get; } =
        new("Hide the values of environment variables", "They can contain passwords and keys.", true);

    /// <summary>Whether closing the window leaves Miru in the tray.</summary>
    public SwitchSetting RunInTray { get; } = new("Keep running in the tray", "Closing hides the window. Turn this off if your desktop does not show a tray icon.", true);

    /// <summary>Whether Miru starts with the session.</summary>
    public SwitchSetting StartAtSignIn { get; } = new("Start when I sign in", "Starts without opening the main window. Use this only with a visible tray icon.", false);

    /// <summary>Whether Miru reads less often on battery.</summary>
    public SwitchSetting SlowOnBattery { get; } = new("Read less often on battery", "It needs the type Batteries.", true);

    /// <summary>How often Miru reads on battery.</summary>
    public ChoiceSetting BatteryInterval { get; } =
        new("On battery, read", "Longer intervals stay as they are.", Intervals.OnBattery, "Every 30 seconds");

    /// <summary>The theme.</summary>
    public ThemeSetting Theme { get; } = new();

    /// <summary>The page that Miru opens on.</summary>
    public ChoiceSetting StartPage { get; } =
        new("Open Miru on", "The next time it starts.", ["Overview", "Hardware", "Processes", "Snapshots"], "Overview");

    /// <summary>The settings on the page about alerts.</summary>
    private Setting[] Alerts => [ProcessorLimit, MemoryLimit, VolumeLimit, HardwareChanges, NetworkChanges];

    /// <summary>The settings on the page about privacy.</summary>
    private SwitchSetting[] Hidden => [HideIdentifiers, HideCommandLines, HideVariables];

    /// <summary>Writes a value, without what the user hides.</summary>
    /// <param name="value">The value.</param>
    /// <param name="type">The type it belongs to.</param>
    /// <returns>The text to show.</returns>
    public string Show(HardwareValue value, SnapshotTypes type)
    {
        ArgumentNullException.ThrowIfNull(value);
        var hide = type == SnapshotTypes.EnvironmentVariables ? HideVariables : HideIdentifiers;
        return !hide.IsOn ? value.Value : value.IsPrivate ? PrivateText.Hidden : PrivateText.Mask(value.Value);
    }

    /// <summary>Lists what this system keeps from standard users. The Akira library knows the same types.</summary>
    /// <returns>The values.</returns>
    private static FactSetting[] ProtectedValues() =>
    [
        new("Processes", "Path and command line", "Only for processes of other users."),
        .. OperatingSystem.IsWindows() ? [new FactSetting("Temperatures", "Every value")]
            : OperatingSystem.IsMacOS() ? [new("Printers", "Some values"), new("Startup items", "Those of other users")]
            : new FactSetting[] { new("Product, base board, BIOS", "Serial numbers"), new("Memory", "Every value"), new("Printers", "Some values"), new("Startup items", "Those of other users") },
    ];

    /// <summary>Reads the version of the assembly that holds a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The version, without the commit.</returns>
    private static string Version(Type type) =>
        type.Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "Unknown";
}
