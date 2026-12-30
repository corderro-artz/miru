namespace Vaporsoft.Miru.Tests;

/// <summary>A made-up computer with Windows, as the library would describe it.</summary>
internal static class SampleComputer
{
    /// <summary>When everything was read.</summary>
    public static readonly DateTimeOffset ReadAt = Local(2026, 12, 23, 14, 32, 8);

    /// <summary>One gigabyte as the system counts it.</summary>
    private const ulong Gigabyte = 1UL << 30;

    /// <summary>The snapshot with every type.</summary>
    public static MachineSnapshot Snapshot { get; } = new()
    {
        MachineName = "WORKSTATION-01",
        CollectedAtUtc = ReadAt,
        ComputerSystem = Ok("Win32_ComputerSystem", new ComputerSystemSnapshot
        {
            Manufacturer = "ASUS",
            Model = "System Product Name",
            Name = "WORKSTATION-01",
            DnsHostName = "workstation-01",
            PCSystemType = PCSystemType.Desktop,
            SystemType = "x64-based PC",
            NumberOfProcessors = 1,
            NumberOfLogicalProcessors = 32,
            TotalPhysicalMemory = 33_500_000_000,
            HypervisorPresent = false,
            SystemFamily = "To be filled by O.E.M.",
            SystemSkuNumber = "SKU",
            Workgroup = "WORKGROUP",
            BootupState = "Normal boot",
            ThermalState = ChassisState.Safe,
            WakeUpType = WakeUpType.PowerSwitch,
        }),
        ComputerSystemProduct = Ok("Win32_ComputerSystemProduct", new ComputerSystemProductSnapshot
        {
            Vendor = "ASUS",
            Name = "System Product Name",
            Version = "System Version",
            IdentifyingNumber = "SAMPLE-0001",
            Uuid = "00000000-0000-0000-0000-000000000002",
        }),
        BaseBoard = Ok("Win32_BaseBoard", new BaseBoardSnapshot
        {
            Manufacturer = "ASUSTeK COMPUTER INC.",
            Product = "ROG STRIX X670E-F GAMING WIFI",
            Name = "Base Board",
            Caption = "Base Board",
            Version = "Rev 1.xx",
            SerialNumber = "SAMPLE-0001",
            Tag = "Base Board",
            HostingBoard = true,
            Replaceable = true,
            Status = "OK",
        }),
        Bios = Ok("Win32_BIOS", new BiosSnapshot
        {
            Manufacturer = "American Megatrends",
            SmbiosBiosVersion = "1905",
            ReleaseDate = new(2024, 1, 12),
            SmbiosPresent = true,
            PrimaryBios = true,
            SerialNumber = "SAMPLE-0001",
            SystemBiosMajorVersion = 5,
            SystemBiosMinorVersion = 27,
            Version = "ALASKA - 1072009",
            SmbiosMajorVersion = 3,
            SmbiosMinorVersion = 5,
            CurrentLanguage = "en|US|iso8859-1",
        }),
        Processors = Ok("Win32_Processor", new ProcessorSnapshot[]
        {
            new()
            {
                Name = "AMD Ryzen 9 7950X     ", Manufacturer = "AuthenticAMD", Architecture = ProcessorArchitecture.X64, NumberOfCores = 16,
                NumberOfEnabledCore = 16, ThreadCount = 32, NumberOfLogicalProcessors = 32, MaxClockSpeed = 4501, CurrentClockSpeed = 4501,
                L2CacheSize = 16UL << 20, L3CacheSize = 64UL << 20, AddressWidth = 64, DataWidth = 64, Level = 25, Stepping = "2",
                VMMonitorModeExtensions = true, LoadPercentage = 34, SecondLevelAddressTranslationExtensions = true,
                SocketDesignation = "AM5", ExtClock = 100, CurrentVoltage = 12, VirtualizationFirmwareEnabled = true,
            },
        }),
        PhysicalMemory = Ok("Win32_PhysicalMemory", new[] { Module("DIMM_A2", "P0 CHANNEL A"), Module("DIMM_B2", "P0 CHANNEL B") }),
        VideoControllers = Ok("Win32_VideoController", new VideoControllerSnapshot[]
        {
            new()
            {
                Name = "NVIDIA GeForce RTX 4080", AdapterCompatibility = "NVIDIA", VideoProcessor = "GeForce RTX 4080", AdapterRam = 16 * Gigabyte,
                CurrentHorizontalResolution = 3840, CurrentVerticalResolution = 2160, InstalledDisplayDrivers = "nvldumdx.dll",
                DriverVersion = "32.0.15.6614", CurrentRefreshRate = 144, DriverDate = new(2026, 12, 4), CurrentBitsPerPixel = 32, MaxRefreshRate = 144,
            },
        }),
        DiskDrives = Ok("Win32_DiskDrive", new[]
        {
            Disk(0, "Samsung SSD 990 PRO", 1_000_202_273_280, "SCSI", "Fixed hard disk media", "4B2QJXD7", 4, 121_601),
            Disk(1, "WD_BLACK SN850X", 4_000_784_417_280, "SCSI", "Fixed hard disk media", "624331WD", 2, 486_401),
            Disk(2, "Seagate Expansion", 2_000_396_321_280, "USB", "External hard disk media", "0712", 1, 243_201),
        }),
        DiskPartitions = Ok("Win32_DiskPartition", new DiskPartitionSnapshot[]
        {
            new()
            {
                DiskIndex = 0, Index = 0, Size = 260UL << 20, Type = "GPT: System", StartingOffset = 1UL << 20, BlockSize = 512,
                BootPartition = true, PrimaryPartition = true, Bootable = true,
            },
            new()
            {
                DiskIndex = 0, Index = 1, Size = 930 * Gigabyte, Type = "GPT: Basic data", StartingOffset = 277UL << 20, BlockSize = 512,
                BootPartition = false, PrimaryPartition = true, Bootable = false,
            },
        }),
        Volumes = Ok("Win32_Volume", new[]
        {
            Volume("C", "System", 930, 130, "NTFS", isBoot: true),
            Volume("D", "Media", 3_686, 2_253, "NTFS"),
            Volume("E", "Backup", 1_843, 1_638, "exFAT"),
        }),
        LogicalDisks = Ok("Win32_LogicalDisk", new LogicalDiskSnapshot[]
        {
            new() { Name = "C:", VolumeName = "System", Size = 930 * Gigabyte, FreeSpace = 130 * Gigabyte, FileSystem = "NTFS", DriveType = DriveType.Fixed },
        }),
        NetworkAdapters = Ok("Win32_NetworkAdapter", new NetworkAdapterSnapshot[]
        {
            new()
            {
                Name = "Intel I225-V", ProductName = "Intel I225-V", NetConnectionId = "Ethernet", NetConnectionStatus = NetConnectionStatus.Connected,
                Speed = 2_500_000_000, AdapterType = "Ethernet 802.3", MacAddress = "02:00:00:00:00:01", PhysicalAdapter = true, NetEnabled = true,
                InterfaceIndex = 12, ServiceName = "e2fexpress", Manufacturer = "Intel", TimeOfLastReset = Local(2026, 12, 20, 10, 14).DateTime,
                Guid = "00000000-0000-0000-0000-000000000001",
            },
            new()
            {
                Name = "Intel Wi-Fi 6E AX210", ProductName = "Intel Wi-Fi 6E AX210", NetConnectionId = "Wi-Fi", NetConnectionStatus = NetConnectionStatus.Disconnected,
                Speed = long.MaxValue, AdapterType = "Ethernet 802.3", MacAddress = "02:00:00:00:00:01", PhysicalAdapter = true, NetEnabled = true,
                InterfaceIndex = 7, ServiceName = "Netwtw14", Manufacturer = "Intel", TimeOfLastReset = Local(2026, 12, 20, 10, 14).DateTime,
                Guid = "00000000-0000-0000-0000-000000000001",
            },
            new() { Name = "WAN Miniport (IP)", PhysicalAdapter = false },
        }),
        NetworkAdapterConfigurations = Ok("Win32_NetworkAdapterConfiguration", new NetworkAdapterConfigurationSnapshot[]
        {
            new()
            {
                Description = "Intel I225-V", InterfaceIndex = 12, IPAddress = ["192.168.1.20"], IPSubnet = ["255.255.255.0"], DefaultIPGateway = ["192.168.1.1"],
                DnsServerSearchOrder = ["192.168.1.1", "1.1.1.1"], DnsDomainSuffixSearchOrder = ["lan"], DnsHostName = "workstation-01", Mtu = 1500,
                DefaultTtl = 128, IPEnabled = true, DhcpEnabled = true, DhcpServer = "192.168.1.1", DhcpLeaseExpires = Local(2026, 12, 24, 10, 14).DateTime,
                TcpipNetbiosOptions = NetbiosOption.Dhcp, WinsEnableLMHostsLookup = false,
            },
            new() { Description = "WAN Miniport (IP)", IPEnabled = false },
        }),
        DesktopMonitors = Ok("Win32_DesktopMonitor", new[] { Monitor("LG ULTRAGEAR", "LG", 3840, 2160, 144), Monitor("DELL U2720Q", "Dell", 2560, 1440, 96) }),
        Printers = Ok("Win32_Printer", new PrinterSnapshot[]
        {
            new()
            {
                Name = "Office printer", DriverName = "Microsoft IPP Class Driver", PortName = "WSD-1", PrinterStatus = PrinterStatus.Idle, Default = true,
                Network = true, Shared = false, Location = " ", HorizontalResolution = 600, VerticalResolution = 600, EnableBidi = true, WorkOffline = false,
            },
        }),
        SoundDevices = Ok("Win32_SoundDevice", new[] { Sound("Realtek USB Audio", "Realtek"), Sound("NVIDIA High Definition Audio", "NVIDIA") }),
        ThermalZones = SnapshotResult<ThermalZoneSnapshot[]>.Fail("WMI:MSAcpi_ThermalZoneTemperature", "Access denied ", 9),
        Fans = Ok("Win32_Fan", Array.Empty<FanSnapshot>()),
        Batteries = Ok("Win32_Battery", Array.Empty<BatterySnapshot>()),
        OperatingSystem = Ok("Win32_OperatingSystem", new OperatingSystemSnapshot
        {
            Caption = "Microsoft Windows 11 Pro",
            Version = "10.0.26100",
            BuildNumber = "26100",
            OSArchitecture = "64-bit",
            LastBootUpTime = Local(2026, 12, 20, 10, 14).DateTime,
            NumberOfProcesses = 312,
            Locale = "0409",
            TotalVisibleMemorySize = 33_500_000_000,
            FreePhysicalMemory = 15_784_000_000,
            SizeStoredInPagingFiles = 5_153_960_755,
            FreeSpaceInPagingFiles = 4_402_341_478,
            TotalVirtualMemorySize = 36 * Gigabyte,
            FreeVirtualMemory = 17_394_617_549,
            BootDevice = @"\Device\HarddiskVolume1",
            InstallDate = new(2026, 2, 3),
            WindowsDirectory = @"C:\Windows",
            OperatingSystemSku = 48,
            MuiLanguages = ["en-US"],
            DataExecutionPreventionSupportPolicy = DataExecutionPreventionPolicy.OptIn,
        }),
        TimeZone = Ok("Win32_TimeZone", new TimeZoneSnapshot
        {
            StandardName = "Central Standard Time",
            DaylightName = "Central Daylight Time",
            Bias = -360,
            DaylightBias = -60,
            DaylightMonth = 3,
            DaylightDay = 2,
            DaylightDayOfWeek = DayOfWeek.Sunday,
            StandardMonth = 11,
            StandardDay = 1,
            StandardDayOfWeek = DayOfWeek.Sunday,
        }),
        UserAccounts = Ok("Win32_UserAccount", new UserAccountSnapshot[]
        {
            new() { Name = "sample", FullName = "Sample User" }, new() { Name = "Guest", Description = "Built-in account for guests" },
        }),
        EnvironmentVariables = Ok("Win32_Environment", new EnvironmentVariableSnapshot[]
        {
            new() { Name = "PATH", UserName = "<SYSTEM>" }, new() { Name = "ComSpec", UserName = "<SYSTEM>", VariableValue = @"C:\Windows\system32\cmd.exe" },
        }),
        Services = Ok("Win32_Service", new ServiceSnapshot[]
        {
            new() { Name = "Spooler", DisplayName = "Print Spooler", State = "Running", StartMode = "Auto" },
            new() { Name = "ALG", DisplayName = "Application Layer Gateway Service", State = "Stopped", StartMode = "Manual" },
        }),
        StartupCommands = Ok("Win32_StartupCommand", new StartupCommandSnapshot[] { new() { Name = "Sample", Command = @"C:\Sample\sample.exe --quiet" } }),
        Processes = Ok("Win32_Process", new[]
        {
            Process("System Idle Process", 0, 0, 8_192, 3, 32, 0, 0, 0, 0, null),
            Process("code.exe", 18240, 7044, 2_576_980_378, 4.1, 62, 2140, 8, 812, 348, @"C:\Program Files\Microsoft VS Code\Code.exe"),
            Process("chrome.exe", 9312, 7044, 2_040_109_466, 2.6, 148, 3920, 8, 1240, 905, @"C:\Program Files\Google\Chrome\Application\chrome.exe"),
            Process("explorer.exe", 7044, 6980, 268_435_456, 0.4, 91, 3120, 8, 96, 41, @"C:\Windows\explorer.exe"),
            Process("MsMpEng.exe", 4180, 912, 524_288_000, 1.2, 41, 980, 8, 5210, 720, null),
            Process("svchost.exe", 1408, 912, 41_943_040, 0, 14, 610, 8, 12, 8, null),
        }),
    };

    /// <summary>The same computer ten seconds later. The processes have used the processor since, and one is new.</summary>
    public static MachineSnapshot Later { get; } = new()
    {
        MachineName = Snapshot.MachineName,
        CollectedAtUtc = ReadAt.AddSeconds(10),
        Processes = new()
        {
            Success = true,
            Source = Snapshot.Processes!.Source,
            CollectedAtUtc = ReadAt.AddSeconds(10),
            Data =
            [
                .. Snapshot.Processes.Data!.Select(process => Copy(process, process.WorkingSetSize, process.UserModeTime * 2)),
                Process("miru.exe", 26004, 7044, 157_286_400, 1, 24, 700, 8, 20, 1, @"C:\Sample\Miru.exe", Local(2026, 12, 23, 14, 32, 10)),
            ],
        },
    };

    /// <summary>Creates a reading of only the load.</summary>
    /// <param name="second">When it is read, in seconds after <see cref="ReadAt"/>.</param>
    /// <param name="processor">The processor load, in percent.</param>
    /// <param name="memory">The memory in use, in percent.</param>
    /// <returns>The snapshot.</returns>
    public static MachineSnapshot Load(double second, double processor, double memory) => new()
    {
        CollectedAtUtc = ReadAt.AddSeconds(second),
        Processors = Ok("Win32_Processor", new ProcessorSnapshot[] { new() { LoadPercentage = (ushort)processor } }),
        OperatingSystem = Ok("Win32_OperatingSystem", new OperatingSystemSnapshot { TotalVisibleMemorySize = 1000, FreePhysicalMemory = 1000 - (ulong)(memory * 10) }),
    };

    /// <summary>Wraps data as a successful result.</summary>
    /// <typeparam name="T">The snapshot type.</typeparam>
    /// <param name="source">The WMI class.</param>
    /// <param name="data">The data.</param>
    /// <returns>The result.</returns>
    public static SnapshotResult<T> Ok<T>(string source, T data) => new()
    {
        Data = data,
        Success = true,
        Source = $"WMI:{source}",
        CollectedAtUtc = ReadAt,
        DurationMs = 12.4,
    };

    /// <summary>Creates a process that has used the processor for a share of ten seconds.</summary>
    /// <param name="name">The name.</param>
    /// <param name="id">The process ID.</param>
    /// <param name="parent">The ID of the parent.</param>
    /// <param name="memory">The memory in use, in bytes.</param>
    /// <param name="load">The share of all processors, in percent.</param>
    /// <param name="threads">The number of threads.</param>
    /// <param name="handles">The number of handles.</param>
    /// <param name="priority">The priority.</param>
    /// <param name="read">The data read, in megabytes.</param>
    /// <param name="written">The data written, in megabytes.</param>
    /// <param name="path">The path, or null if it needs administrator rights.</param>
    /// <param name="started">The start, or null for the start of the computer.</param>
    /// <returns>The process.</returns>
    public static ProcessSnapshot Process(
        string name, uint id, uint parent, ulong memory, double load, uint threads, uint handles, uint priority, ulong read, ulong written, string? path, DateTimeOffset? started = null) => new()
        {
            Name = name,
            ProcessId = id,
            ParentProcessId = parent,
            WorkingSetSize = memory,
            ThreadCount = threads,
            HandleCount = handles,
            Priority = priority,
            ReadTransferCount = read << 20,
            WriteTransferCount = written << 20,
            ExecutablePath = path,
            KernelModeTime = 0,
            UserModeTime = (ulong)(load / 100 * 10 * TimeSpan.TicksPerSecond * Environment.ProcessorCount),
            CreationDate = (started ?? Local(2026, 12, 20, 10, 16)).DateTime,
        };

    /// <summary>Creates a volume with a drive letter.</summary>
    /// <param name="letter">The letter.</param>
    /// <param name="label">The label.</param>
    /// <param name="size">The size in gigabytes.</param>
    /// <param name="free">The free space in gigabytes.</param>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="isBoot">Whether the system is on it.</param>
    /// <returns>The volume.</returns>
    public static VolumeSnapshot Volume(string letter, string label, ulong size, ulong free, string fileSystem, bool isBoot = false) => new()
    {
        Name = $@"{letter}:\",
        DriveLetter = $"{letter}:",
        Label = label,
        Capacity = size * Gigabyte,
        FreeSpace = free * Gigabyte,
        FileSystem = fileSystem,
        DriveType = DriveType.Fixed,
        BootVolume = isBoot,
        PageFilePresent = isBoot,
        SystemVolume = false,
        BlockSize = 4096,
        IndexingEnabled = true,
        Compressed = false,
        Automount = true,
    };

    /// <summary>Creates a disk drive.</summary>
    /// <param name="index">The number of the disk.</param>
    /// <param name="model">The model.</param>
    /// <param name="size">The size in bytes.</param>
    /// <param name="connection">The interface.</param>
    /// <param name="media">The kind of media.</param>
    /// <param name="firmware">The firmware.</param>
    /// <param name="partitions">The number of partitions.</param>
    /// <param name="cylinders">The number of cylinders.</param>
    /// <returns>The disk drive.</returns>
    public static DiskDriveSnapshot Disk(
        uint index, string model, ulong size, string connection, string media, string firmware, uint partitions, ulong cylinders) => new()
        {
            Model = model,
            Size = size,
            InterfaceType = connection,
            MediaType = media,
            FirmwareRevision = firmware,
            Partitions = partitions,
            BytesPerSector = 512,
            TotalSectors = size / 512,
            Index = index,
            DeviceId = $@"\\.\PHYSICALDRIVE{index}",
            MediaLoaded = true,
            SerialNumber = "SAMPLE-0001",
            ScsiBus = 0,
            ScsiPort = (ushort)index,
            TotalCylinders = cylinders,
            TracksPerCylinder = 255,
            Status = "OK",
        };

    /// <summary>Copies a process with another use of memory and of the processor.</summary>
    /// <param name="process">The process.</param>
    /// <param name="memory">The memory in use, in bytes.</param>
    /// <param name="time">The time on the processor.</param>
    /// <returns>The copy.</returns>
    private static ProcessSnapshot Copy(ProcessSnapshot process, ulong? memory, ulong? time) => new()
    {
        Name = process.Name,
        ProcessId = process.ProcessId,
        ParentProcessId = process.ParentProcessId,
        WorkingSetSize = memory,
        ThreadCount = process.ThreadCount,
        HandleCount = process.HandleCount,
        Priority = process.Priority,
        ReadTransferCount = process.ReadTransferCount,
        WriteTransferCount = process.WriteTransferCount,
        ExecutablePath = process.ExecutablePath,
        KernelModeTime = process.KernelModeTime,
        UserModeTime = time,
        CreationDate = process.CreationDate,
    };

    /// <summary>Creates a memory module.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="bank">The bank.</param>
    /// <returns>The module.</returns>
    private static PhysicalMemorySnapshot Module(string slot, string bank) => new()
    {
        Capacity = 16 * Gigabyte,
        SmbiosMemoryType = SmbiosMemoryType.Ddr5,
        FormFactor = MemoryFormFactor.Dimm,
        DeviceLocator = slot,
        BankLabel = bank,
        Speed = 6000,
        ConfiguredClockSpeed = 6000,
        ConfiguredVoltage = 1350,
        MinVoltage = 1100,
        MaxVoltage = 1350,
        DataWidth = 64,
        TotalWidth = 64,
        Manufacturer = "G.Skill",
        PartNumber = "F5-6000J3038F16G",
        SerialNumber = "SAMPLE-0001",
        InterleaveDataDepth = 1,
        InterleavePosition = 1,
    };

    /// <summary>Creates a display.</summary>
    /// <param name="name">The name.</param>
    /// <param name="maker">The maker.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="density">The pixels per inch.</param>
    /// <returns>The display.</returns>
    private static DesktopMonitorSnapshot Monitor(string name, string maker, uint width, uint height, uint density) => new()
    {
        Name = name,
        MonitorType = name,
        MonitorManufacturer = maker,
        ScreenWidth = width,
        ScreenHeight = height,
        PixelsPerXLogicalInch = density,
        Availability = Availability.Running,
    };

    /// <summary>Creates a sound device.</summary>
    /// <param name="name">The name.</param>
    /// <param name="maker">The maker.</param>
    /// <returns>The device.</returns>
    private static SoundDeviceSnapshot Sound(string name, string maker) =>
        new() { Name = name, ProductName = name, Description = name, Manufacturer = maker, Status = "OK" };

    /// <summary>Creates a moment in the time zone of the test.</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month.</param>
    /// <param name="day">The day.</param>
    /// <param name="hour">The hour.</param>
    /// <param name="minute">The minute.</param>
    /// <param name="second">The second.</param>
    /// <returns>The moment.</returns>
    private static DateTimeOffset Local(int year, int month, int day, int hour, int minute, int second = 0) =>
        new(new DateTime(year, month, day, hour, minute, second, DateTimeKind.Local));
}
