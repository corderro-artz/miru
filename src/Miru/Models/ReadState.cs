namespace Vaporsoft.Miru.Models;

/// <summary>What came back when a kind of hardware was read.</summary>
public enum ReadState
{
    /// <summary>The first reading has not arrived yet.</summary>
    Waiting,

    /// <summary>The user turned the type off.</summary>
    Off,

    /// <summary>The values were read.</summary>
    Complete,

    /// <summary>The values were read, but the system refused some of them.</summary>
    Partial,

    /// <summary>The computer has none.</summary>
    Empty,

    /// <summary>The system does not know the type.</summary>
    Unsupported,

    /// <summary>The system asks for administrator rights.</summary>
    Locked,

    /// <summary>The reading did not work.</summary>
    Failed,
}
