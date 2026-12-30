using System.Globalization;
using Vaporsoft.Miru.Naming;
using static Vaporsoft.Miru.Models.Display;

namespace Vaporsoft.Miru.Models;

/// <summary>
/// Everything that the page Hardware shows, in its order. To show another value, add it here. The name of its property
/// in the library comes from the code.
/// </summary>
public static class HardwareCatalog
{
    /// <summary>Values that only Windows has.</summary>
    private const string Windows = "Windows";

    /// <summary>Values that macOS does not have.</summary>
    private const string WindowsAndLinux = "Windows and Linux";

    /// <summary>Values that Linux does not have.</summary>
    private const string WindowsAndMacOS = "Windows and macOS";

    /// <summary>The kinds, in the order of the sidebar.</summary>
    public static IReadOnlyList<HardwareType> Types { get; } =
    [
        new HardwareType<ComputerSystemSnapshot>("pc", "Computer", "server", "Computer", SnapshotTypes.ComputerSystem, all => all.ComputerSystem)
        {
            Title = x => x.Name,
            Summarize = parts => Words(parts[0].PCSystemType) ?? parts[0].Model,
            Values =
            [
                new("Maker", x => x.Manufacturer),
                new("Model", x => x.Model),
                new("Name", x => x.Name),
                new("Network name", x => x.DnsHostName),
                new("Kind", x => Words(x.PCSystemType)),
                new("System type", x => x.SystemType),
                new("Processors", x => Count(x.NumberOfProcessors)),
                new("Logical processors", x => Count(x.NumberOfLogicalProcessors)),
                new("Memory", x => Bytes(x.TotalPhysicalMemory)),
                new("Hypervisor", x => Either(x.HypervisorPresent, "Running", "Not running")),
                new("Family", x => x.SystemFamily, WindowsAndLinux),
                new("SKU number", x => x.SystemSkuNumber, WindowsAndLinux),
                new("Workgroup", x => x.Workgroup, Windows),
                new("Boot state", x => x.BootupState, Windows),
                new("Thermal state", x => Words(x.ThermalState), Windows),
                new("Woken by", x => Words(x.WakeUpType), Windows),
            ],
        },
        new HardwareType<ComputerSystemProductSnapshot>("product", "Computer", "tag", "Product", SnapshotTypes.ComputerSystemProduct, all => all.ComputerSystemProduct)
        {
            DeviceTitle = DeviceNames.For,
            Title = x => x.Name,
            Summarize = parts => parts[0].Vendor,
            Values =
            [
                new("Maker", x => x.Vendor),
                new("Name", x => x.Name),
                new("Version", x => x.Version),
                new("Serial number", x => x.IdentifyingNumber, IsPrivate: true),
                new("Identifier", x => x.Uuid, IsPrivate: true),
                new("SKU number", x => x.SkuNumber, WindowsAndLinux),
            ],
        },
        new HardwareType<BaseBoardSnapshot>("board", "Computer", "layout-grid", "Base board", SnapshotTypes.BaseBoard, all => all.BaseBoard)
        {
            Title = x => x.Product,
            Summarize = parts => parts[0].Product,
            Values =
            [
                new("Maker", x => x.Manufacturer),
                new("Product", x => x.Product),
                new("Name", x => x.Name),
                new("Caption", x => x.Caption),
                new("Revision", x => x.Version, WindowsAndLinux),
                new("Serial number", x => x.SerialNumber, WindowsAndLinux, IsPrivate: true),
                new("Tag", x => x.Tag, WindowsAndLinux),
                new("Hosting board", x => Either(x.HostingBoard), Windows),
                new("Replaceable", x => Either(x.Replaceable), Windows),
                new("Status", x => x.Status, Windows),
            ],
        },
        new HardwareType<BiosSnapshot>("bios", "Computer", "chip", "BIOS", SnapshotTypes.Bios, all => all.Bios)
        {
            Title = x => $"{x.Manufacturer} {x.SmbiosBiosVersion}",
            Summarize = parts => parts[0].SmbiosBiosVersion,
            Values =
            [
                new("Maker", x => x.Manufacturer),
                new("Version", x => x.SmbiosBiosVersion),
                new("Released", x => Day(x.ReleaseDate)),
                new("SMBIOS table", x => Either(x.SmbiosPresent, "Present", "Not present")),
                new("Primary", x => Either(x.PrimaryBios)),
                new("Serial number", x => x.SerialNumber, IsPrivate: true),
                new("System BIOS", x => Version(x.SystemBiosMajorVersion, x.SystemBiosMinorVersion), WindowsAndLinux),
                new("Vendor version", x => x.Version, WindowsAndMacOS),
                new("SMBIOS version", x => Version(x.SmbiosMajorVersion, x.SmbiosMinorVersion), Windows),
                new("Language", x => x.CurrentLanguage, Windows),
            ],
        },
        new HardwareType<ProcessorSnapshot>("cpu", "Computer", "cpu", "Processor", SnapshotTypes.Processors, all => all.Processors)
        {
            Location = x => x.SocketDesignation,
            DeviceTitle = x => DeviceNames.For(x, showsCoreCount: true),
            Title = x => x.Name,
            Summarize = parts => parts.All(part => part.NumberOfCores is > 0) ? $"{parts.Sum(part => part.NumberOfCores)} cores" : "–",
            Values =
            [
                new("Maker", x => x.Manufacturer),
                new("Architecture", x => Words(x.Architecture)?.ToLowerInvariant()),
                new("Cores", x => Count(x.NumberOfCores)),
                new("Enabled cores", x => Count(x.NumberOfEnabledCore)),
                new("Threads", x => Count(x.ThreadCount)),
                new("Logical processors", x => Count(x.NumberOfLogicalProcessors)),
                new("Maximum clock", x => Measure(x.MaxClockSpeed, "MHz")),
                new("Level 2 cache", x => Bytes(x.L2CacheSize)),
                new("Level 3 cache", x => Bytes(x.L3CacheSize)),
                new("Address width", x => Bits(x.AddressWidth)),
                new("Data width", x => Bits(x.DataWidth)),
                new("Level", x => Count(x.Level)),
                new("Stepping", x => x.Stepping),
                new("Virtualization", x => Either(x.VMMonitorModeExtensions, "Supported", "Not supported"), Note: "Windows says no while a hypervisor runs"),
                new("Load", x => Percent(x.LoadPercentage)),
                new("Current clock", x => Measure(x.CurrentClockSpeed, "MHz"), WindowsAndLinux),
                new("Second-level paging", x => Either(x.SecondLevelAddressTranslationExtensions, "Supported", "Not supported"), WindowsAndLinux, "Windows says no while a hypervisor runs"),
                new("Socket", x => x.SocketDesignation, Windows),
                new("External clock", x => Measure(x.ExtClock, "MHz"), Windows),
                new("Voltage", x => Volts(x.CurrentVoltage, 10), Windows),
                new("Firmware virtualization", x => Either(x.VirtualizationFirmwareEnabled, "On", "Off"), Windows),
            ],
        },
        new HardwareType<PhysicalMemorySnapshot>("ram", "Computer", "ram", "Memory", SnapshotTypes.PhysicalMemory, all => all.PhysicalMemory)
        {
            DeviceTitle = DeviceNames.For,
            Location = x => x.DeviceLocator,
            Title = x => x.DeviceLocator,
            Summarize = parts => parts.Length == 1 ? "1 module" : $"{parts.Length} modules",
            Values =
            [
                new("Size", x => Bytes(x.Capacity)),
                new("Type", x => Capitals(x.SmbiosMemoryType)),
                new("Form", x => Capitals(x.FormFactor)),
                new("Slot", x => x.DeviceLocator),
                new("Bank", x => x.BankLabel),
                new("Rated speed", x => Measure(x.Speed, "MT/s")),
                new("Running at", x => Measure(x.ConfiguredClockSpeed, "MT/s")),
                new("Voltage", x => Volts(x.ConfiguredVoltage, 1000)),
                new("Voltage range", x => x.MinVoltage is > 0 && x.MaxVoltage is > 0 ? $"{Volts(x.MinVoltage, 1000)![..^2]} to {Volts(x.MaxVoltage, 1000)}" : null),
                new("Data width", x => Bits(x.DataWidth)),
                new("Total width", x => Bits(x.TotalWidth)),
                new("Maker", x => x.Manufacturer),
                new("Part number", x => x.PartNumber),
                new("Serial number", x => x.SerialNumber, IsPrivate: true),
                new("Interleave depth", x => Count(x.InterleaveDataDepth), Windows),
                new("Interleave position", x => Count(x.InterleavePosition), Windows),
            ],
        },
        new HardwareType<VideoControllerSnapshot>("gpu", "Computer", "gpu", "Graphics", SnapshotTypes.VideoControllers, all => all.VideoControllers)
        {
            SessionLocation = true,
            Location = x => x.AdapterId,
            DeviceTitle = DeviceNames.For,
            Title = x => x.Name,
            Summarize = parts => parts.Length == 1 ? Bytes(parts[0].AdapterRam) ?? "1 adapter" : $"{parts.Length} adapters",
            Values =
            [
                new("Maker", x => x.AdapterCompatibility),
                new("Processor", x => x.VideoProcessor),
                new("Graphics memory", x => Bytes(x.AdapterRam), Note: "From the registry on Windows"),
                new("Adapter-reported width", x => Measure(x.CurrentHorizontalResolution, "px")),
                new("Adapter-reported height", x => Measure(x.CurrentVerticalResolution, "px")),
                new("Drivers", x => x.InstalledDisplayDrivers),
                new("Driver version", x => x.DriverVersion, WindowsAndLinux),
                new("Adapter-reported refresh", x => Measure(x.CurrentRefreshRate, "Hz"), WindowsAndMacOS),
                new("Driver date", x => Day(x.DriverDate), Windows),
                new("Color depth", x => Bits(x.CurrentBitsPerPixel), Windows),
                new("Highest refresh rate", x => Measure(x.MaxRefreshRate, "Hz"), Windows),
            ],
        },
        new HardwareType<DiskDriveSnapshot>("disk", "Storage", "hard-drive", "Disk drives", SnapshotTypes.DiskDrives, all => all.DiskDrives)
        {
            Location = x => x.Index?.ToString(CultureInfo.InvariantCulture),
            Title = x => x.Model,
            Values =
            [
                new("Model", x => x.Model),
                new("Size", x => DiskSize(x.Size)),
                new("Connection", x => x.InterfaceType),
                new("Media", x => x.MediaType),
                new("Firmware", x => x.FirmwareRevision),
                new("Partitions", x => Count(x.Partitions)),
                new("Sector size", x => Bytes(x.BytesPerSector)),
                new("Sectors", x => Count(x.TotalSectors)),
                new("Index", x => Count(x.Index)),
                new("Path", x => x.DeviceId, Note: "/dev/… on Linux and macOS"),
                new("Media loaded", x => Either(x.MediaLoaded)),
                new("Serial number", x => x.SerialNumber, IsPrivate: true),
                new("SCSI bus and port", x => List(Count(x.ScsiBus), Count(x.ScsiPort)), WindowsAndLinux),
                new("Cylinders", x => Count(x.TotalCylinders), Windows),
                new("Tracks per cylinder", x => Count(x.TracksPerCylinder), Windows),
                new("Status", x => x.Status, Windows),
            ],
        },
        new HardwareType<DiskPartitionSnapshot>("part", "Storage", "columns", "Partitions", SnapshotTypes.DiskPartitions, all => all.DiskPartitions)
        {
            Title = x => $"Disk {x.DiskIndex}, partition {x.Index}",
            Values =
            [
                new("Size", x => Bytes(x.Size)),
                new("Type", x => x.Type),
                new("Disk", x => Count(x.DiskIndex)),
                new("Index", x => Count(x.Index)),
                new("Starts at", x => Bytes(x.StartingOffset)),
                new("Block size", x => Bytes(x.BlockSize)),
                new("Boot partition", x => Either(x.BootPartition)),
                new("Primary partition", x => Either(x.PrimaryPartition), Windows),
                new("Bootable", x => Either(x.Bootable), Windows),
            ],
        },
        new HardwareType<VolumeSnapshot>("vol", "Storage", "layers", "Volumes", SnapshotTypes.Volumes, all => all.Volumes)
        {
            Title = x => VolumeUse.IsHidden(x) ? x.Label ?? "Without a letter" : x.Name,
            Values =
            [
                new("Label", x => x.Label),
                new("Size", x => Bytes(x.Capacity)),
                new("Free", x => Bytes(x.FreeSpace)),
                new("File system", x => x.FileSystem),
                new("Kind", x => Drive(x.DriveType)),
                new("Boot volume", x => Either(x.BootVolume)),
                new("Page file", x => Either(x.PageFilePresent), Note: "Swap on Linux"),
                new("Mounted at", x => x.Name, Note: "/ or /mnt/… on Linux"),
                new("System volume", x => Either(x.SystemVolume), WindowsAndLinux),
                new("Block size", x => Bytes(x.BlockSize), WindowsAndMacOS),
                new("Drive letter", x => x.DriveLetter, Windows),
                new("Indexed", x => Either(x.IndexingEnabled), Windows),
                new("Compressed", x => Either(x.Compressed), Windows),
                new("Mounts itself", x => Either(x.Automount), Windows),
            ],
        },
        new HardwareType<LogicalDiskSnapshot>("logical", "Storage", "folder", "Logical disks", SnapshotTypes.LogicalDisks, all => all.LogicalDisks)
        {
            Title = x => x.Name,
            Values =
            [
                new("Label", x => x.VolumeName),
                new("Size", x => Bytes(x.Size)),
                new("Free", x => Bytes(x.FreeSpace)),
                new("File system", x => x.FileSystem),
                new("Kind", x => Drive(x.DriveType)),
                new("Access", x => Words(x.Access)),
                new("Network path", x => x.ProviderName),
                new("Serial number", x => x.VolumeSerialNumber, IsPrivate: true),
                new("Block size", x => Bytes(x.BlockSize), WindowsAndMacOS),
                new("Compressed", x => Either(x.Compressed), Windows),
            ],
        },
        new HardwareType<NetworkAdapterSnapshot>("net", "Network", "wifi", "Adapters", SnapshotTypes.NetworkAdapters, all => all.NetworkAdapters)
        {
            Location = x => x.InterfaceIndex?.ToString(CultureInfo.InvariantCulture),
            DeviceTitle = DeviceNames.For,
            Title = x => x.Name,
            Missing = "The system lists no network adapters.",
            Values =
            [
                new("Connection", x => x.NetConnectionId),
                new("State", x => Words(x.NetConnectionStatus)),
                new("Speed", x => Speed(x.Speed)),
                new("Type", x => x.AdapterType),
                new("Hardware address", x => x.MacAddress, IsPrivate: true),
                new("Physical", x => Either(x.PhysicalAdapter)),
                new("Enabled", x => Either(x.NetEnabled)),
                new("Interface index", x => Count(x.InterfaceIndex)),
                new("Driver", x => x.ServiceName),
                new("Maker", x => x.Manufacturer, WindowsAndLinux),
                new("Product", x => x.ProductName, WindowsAndLinux),
                new("Last reset", x => Moment(x.TimeOfLastReset), Windows),
                new("Identifier", x => x.Guid, Windows, IsPrivate: true),
            ],
        },
        new HardwareType<NetworkAdapterConfigurationSnapshot>("ip", "Network", "router", "Addresses", SnapshotTypes.NetworkAdapterConfigurations, all => all.NetworkAdapterConfigurations)
        {
            Location = x => x.InterfaceIndex?.ToString(CultureInfo.InvariantCulture),
            IsShown = x => x.IPEnabled ?? true,
            Title = x => x.Description,
            Missing = "No network gives this computer an address.",
            Values =
            [
                new("Interface index", x => Count(x.InterfaceIndex)),
                new("Address", x => List(x.IPAddress)),
                new("Subnet", x => List(x.IPSubnet)),
                new("Gateway", x => List(x.DefaultIPGateway)),
                new("Name servers", x => List(x.DnsServerSearchOrder)),
                new("Search domains", x => List(x.DnsDomainSuffixSearchOrder)),
                new("Network name", x => x.DnsHostName),
                new("Packet size (MTU)", x => Count(x.Mtu)),
                new("Time to live", x => Count(x.DefaultTtl)),
                new("In use", x => Either(x.IPEnabled)),
                new("DHCP", x => Either(x.DhcpEnabled, "On", "Off"), WindowsAndLinux),
                new("DHCP server", x => x.DhcpServer, WindowsAndLinux),
                new("Lease ends", x => Moment(x.DhcpLeaseExpires), Windows),
                new("NetBIOS over TCP/IP", x => x.TcpipNetbiosOptions switch { NetbiosOption.Dhcp => "Default", var option => Words(option) }, Windows),
                new("WINS lookup", x => Either(x.WinsEnableLMHostsLookup, "On", "Off"), Windows),
            ],
        },
        new HardwareType<DesktopMonitorSnapshot>("mon", "Peripherals", "display", "Displays", SnapshotTypes.DesktopMonitors, all => all.DesktopMonitors)
        {
            SessionLocation = true,
            Location = x => x.DisplayId,
            Relation = DisplayAdapter,
            Title = x => x.Name,
            Values =
            [
                new("Active mode", x => Mode(x.ActivePixelWidth, x.ActivePixelHeight)),
                new("Nominal refresh", x => Hertz(x.RefreshRateHz)),
                new("Primary", x => Either(x.IsPrimary), WindowsAndMacOS),
                new("Active", x => Either(x.IsActive)),
                new("Connected", x => Either(x.IsConnected)),
                new("Mirrored", x => Either(x.IsMirrored)),
                new("Connector", x => x.Connector),
                new("Desktop size", x => Mode(x.LogicalWidth, x.LogicalHeight), WindowsAndMacOS),
                new("Desktop position", x => x.LogicalX.HasValue && x.LogicalY.HasValue ? FormattableString.Invariant($"{x.LogicalX}, {x.LogicalY}") : null, WindowsAndMacOS),
                new("Preferred mode", x => Mode(x.PreferredPixelWidth, x.PreferredPixelHeight), WindowsAndLinux),
                new("Rotation", x => x.RotationDegrees is { } degrees ? FormattableString.Invariant($"{degrees} degrees") : null, WindowsAndMacOS),
                new("Mode source", x => x.ModeSource),
                new("Maker", x => x.MonitorManufacturer),
                new("Type", x => x.MonitorType),
                new("Reported width", x => Measure(x.ScreenWidth, "px")),
                new("Reported height", x => Measure(x.ScreenHeight, "px")),
                new("Pixels per inch", x => Count(x.PixelsPerXLogicalInch), Windows),
                new("Availability", x => Words(x.Availability), Windows),
            ],
        },
        new HardwareType<PrinterSnapshot>("prn", "Peripherals", "print", "Printers", SnapshotTypes.Printers, all => all.Printers)
        {
            Title = x => x.Name,
            Missing = "No printer is set up on this computer.",
            Values =
            [
                new("Driver", x => x.DriverName),
                new("Port", x => x.PortName),
                new("State", x => Words(x.PrinterStatus)),
                new("Default", x => Either(x.Default)),
                new("Network", x => Either(x.Network)),
                new("Shared", x => Either(x.Shared)),
                new("Location", x => x.Location),
                new("Resolution", x => x.HorizontalResolution is > 0 ? $"{x.HorizontalResolution} × {x.VerticalResolution}" : null, Windows),
                new("Duplex messages", x => Either(x.EnableBidi, "On", "Off"), Windows),
                new("Works offline", x => Either(x.WorkOffline), Windows),
            ],
        },
        new HardwareType<SoundDeviceSnapshot>("snd", "Peripherals", "speaker", "Sound", SnapshotTypes.SoundDevices, all => all.SoundDevices)
        {
            DeviceTitle = DeviceNames.For,
            Title = x => x.Name,
            Values =
            [
                new("Maker", x => x.Manufacturer),
                new("Product", x => x.ProductName),
                new("Description", x => x.Description, WindowsAndLinux),
                new("Status", x => x.Status, Windows),
            ],
        },
        new HardwareType<ThermalZoneSnapshot>("temp", "Sensors", "thermometer", "Temperatures", SnapshotTypes.ThermalZones, all => all.ThermalZones)
        {
            DeviceTitle = DeviceNames.For,
            Title = x => x.InstanceName,
            Summarize = parts => Celsius(parts.Max(part => part.CurrentTemperature)) ?? $"{parts.Length}",
            Missing = "The system lists no temperatures. Many boards don’t report them.",
            Values =
            [
                new("Temperature", x => Celsius(x.CurrentTemperature)),
                new("In use", x => Either(x.Active)),
                new("Slows down at", x => Celsius(x.PassiveTripPoint), WindowsAndLinux),
                new("Turns off at", x => Celsius(x.CriticalTripPoint), WindowsAndLinux),
            ],
        },
        new HardwareType<FanSnapshot>("fan", "Sensors", "fan", "Fans", SnapshotTypes.Fans, all => all.Fans)
        {
            Title = x => x.Name,
            Missing = "The system lists no fans. Many boards don’t report them.",
            Values =
            [
                new("Wanted speed", x => Measure(x.DesiredSpeed, "rpm")),
                new("Changes its speed", x => Either(x.VariableSpeed)),
                new("Active cooling", x => Either(x.ActiveCooling)),
                new("Status", x => x.Status, Windows),
            ],
        },
        new HardwareType<BatterySnapshot>("bat", "Sensors", "battery", "Batteries", SnapshotTypes.Batteries, all => all.Batteries)
        {
            Title = x => x.Name,
            Summarize = parts => Percent(parts[0].EstimatedChargeRemaining) ?? $"{parts.Length}",
            Missing = "This computer has no battery.",
            Values =
            [
                new("Charge", x => Percent(x.EstimatedChargeRemaining)),
                new("State", x => Words(x.BatteryStatus)),

                // Windows gives this number while it is charging.
                new("Time left", x => x.EstimatedRunTime is 71_582_788 ? null : Measure(x.EstimatedRunTime, "min")),
                new("Time until full", x => Measure(x.TimeToFullCharge, "min")),
                new("Chemistry", x => Words(x.Chemistry), WindowsAndLinux),
                new("Design capacity", x => Measure(x.DesignCapacity, "mWh"), WindowsAndLinux),
                new("Full capacity", x => Measure(x.FullChargeCapacity, "mWh"), WindowsAndLinux),
                new("Design voltage", x => Volts(x.DesignVoltage, 1000), WindowsAndLinux),
                new("Status", x => x.Status, Windows),
            ],
        },
        new HardwareType<OperatingSystemSnapshot>("os", "System", "window", "Operating system", SnapshotTypes.OperatingSystem, all => all.OperatingSystem)
        {
            Title = x => x.Caption?.Replace("Microsoft ", string.Empty, StringComparison.Ordinal),
            Summarize = parts => parts[0].Caption?.Replace("Microsoft Windows ", string.Empty, StringComparison.Ordinal),
            Values =
            [
                new("Version", x => x.Version),
                new("Build", x => x.BuildNumber),
                new("Architecture", x => x.OSArchitecture),
                new("Started", x => Moment(x.LastBootUpTime)),
                new("Processes", x => Count(x.NumberOfProcesses)),
                new("Language region", x => x.Locale),
                new("Memory", x => Bytes(x.TotalVisibleMemorySize)),
                new("Memory free", x => Bytes(x.FreePhysicalMemory)),
                new("Page file", x => Bytes(x.SizeStoredInPagingFiles), Note: "Swap on Linux and macOS"),
                new("Page file free", x => Bytes(x.FreeSpaceInPagingFiles), Note: "Swap on Linux and macOS"),
                new("Virtual memory", x => Bytes(x.TotalVirtualMemorySize)),
                new("Virtual memory free", x => Bytes(x.FreeVirtualMemory)),
                new("Boot device", x => x.BootDevice, WindowsAndMacOS),
                new("Installed", x => Day(x.InstallDate), Windows),
                new("Windows folder", x => x.WindowsDirectory, Windows),
                new("Edition number", x => Count(x.OperatingSystemSku), Windows),
                new("Languages", x => List(x.MuiLanguages), Windows),
                new("Data execution prevention", x => x.DataExecutionPreventionSupportPolicy switch
                {
                    DataExecutionPreventionPolicy.OptIn => "On for Windows",
                    DataExecutionPreventionPolicy.OptOut => "On, with exceptions",
                    var policy => Words(policy),
                }, Windows),
            ],
        },
        new HardwareType<TimeZoneSnapshot>("tz", "System", "globe", "Time zone", SnapshotTypes.TimeZone, all => all.TimeZone)
        {
            Title = x => x.StandardName,
            Summarize = parts => Offset(parts[0].Bias),
            Values =
            [
                new("Standard name", x => x.StandardName, Note: "/etc/localtime elsewhere"),
                new("Summer name", x => x.DaylightName),
                new("Offset", x => Minutes(x.Bias)),
                new("Summer offset", x => Minutes(x.DaylightBias)),
                new("Summer starts", x => ChangeDay(x.DaylightMonth, x.DaylightDay, x.DaylightDayOfWeek)),
                new("Summer ends", x => ChangeDay(x.StandardMonth, x.StandardDay, x.StandardDayOfWeek)),
            ],
        },
        new HardwareType<UserAccountSnapshot>("users", "System", "users", "User accounts", SnapshotTypes.UserAccounts, all => all.UserAccounts)
        {
            Row = x => new(x.Name ?? string.Empty, x.FullName is { Length: > 0 } name ? name : x.Description ?? string.Empty, nameof(x.FullName)),
        },
        new HardwareType<EnvironmentVariableSnapshot>("variables", "System", "variable", "Variables", SnapshotTypes.EnvironmentVariables, all => all.EnvironmentVariables)
        {
            // The library leaves the value out unless the user asked for it.
            Row = x => new(x.Name ?? string.Empty, x.VariableValue ?? "Hidden", nameof(x.VariableValue), IsPrivate: true),
        },
        new HardwareType<ServiceSnapshot>("services", "Software", "settings", "Services", SnapshotTypes.Services, all => all.Services)
        {
            Row = x => new(x.DisplayName ?? x.Name ?? string.Empty, x.State ?? string.Empty, nameof(x.State)),
        },
        new HardwareType<StartupCommandSnapshot>("startup", "Software", "power", "Startup items", SnapshotTypes.StartupCommands, all => all.StartupCommands)
        {
            Row = x => new(x.Name ?? string.Empty, x.Command ?? string.Empty, nameof(x.Command)),
        },
    ];

    /// <summary>Names an adapter only when the current acquisition explicitly links exactly one adapter to this target.</summary>
    /// <param name="display">One monitor.</param>
    /// <param name="snapshot">The same collection, not a historical cache.</param>
    /// <returns>A public adapter name, never the provider's opaque identifier.</returns>
    private static HardwareValue? DisplayAdapter(DesktopMonitorSnapshot display, MachineSnapshot snapshot)
    {
        if (display.AdapterId is not { Length: > 0 } id || snapshot.VideoControllers is not { Success: true, Data: { } gpus })
        {
            return null;
        }

        var matches = gpus.Where(gpu => string.Equals(gpu.AdapterId, id, StringComparison.Ordinal)).Take(2).ToArray();
        return matches is [{ Name: { Length: > 0 } name }] ? new("Graphics adapter", name, "Adapter", "Matched by the provider in this reading") : null;
    }

    /// <summary>Writes a version of two numbers.</summary>
    /// <param name="major">The first number.</param>
    /// <param name="minor">The second number.</param>
    /// <returns>Such as "5.27".</returns>
    private static string? Version(int? major, int? minor) => major is null ? null : $"{major}.{minor ?? 0}";

    /// <summary>Writes the kind of a drive.</summary>
    /// <param name="type">The kind.</param>
    /// <returns>Such as "Local disk".</returns>
    private static string? Drive(DriveType? type) => type == DriveType.Fixed ? "Local disk" : Words(type);

    /// <summary>Writes the day on which the clock changes.</summary>
    /// <param name="month">The month, or 0 if the clock does not change.</param>
    /// <param name="week">Which of these weekdays in the month. 5 is the last one.</param>
    /// <param name="day">The day of the week.</param>
    /// <returns>Such as "Second Sunday in March".</returns>
    private static string? ChangeDay(uint? month, uint? week, DayOfWeek? day) => month is >= 1 and <= 12 && week is >= 1 and <= 5
        ? $"{new[] { "First", "Second", "Third", "Fourth", "Last" }[week.Value - 1]} {day} in {CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName((int)month.Value)}"
        : null;
    /// <summary>Only complete, positive dimensions describe a mode.</summary>
    /// <param name="width">Width in the same coordinate system.</param>
    /// <param name="height">Height in the same coordinate system.</param>
    /// <returns>Paired dimensions or null.</returns>
    private static string? Mode(uint? width, uint? height) =>
        width is > 0 && height is > 0 ? FormattableString.Invariant($"{width} × {height}") : null;

    /// <summary>Preserves fractional nominal refresh; never infers it from a graphics adapter.</summary>
    /// <param name="value">Measured nominal refresh.</param>
    /// <returns>Hertz or null when unavailable.</returns>
    private static string? Hertz(double? value) =>
        value is > 0 and { } rate && double.IsFinite(rate) ? FormattableString.Invariant($"{rate:0.###} Hz") : null;
}
