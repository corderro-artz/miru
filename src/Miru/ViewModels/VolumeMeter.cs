using Vaporsoft.Miru.Models;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>A volume and whether it is fuller than the limit in the settings.</summary>
/// <param name="Volume">The volume.</param>
/// <param name="IsOverLimit">Whether it is fuller than the limit.</param>
public sealed record VolumeMeter(VolumeUse Volume, bool IsOverLimit)
{
    /// <summary>The share from which the meter has the color of a warning. A volume under the limit never has it.</summary>
    public double WarnAt => IsOverLimit ? 0 : double.NaN;

    /// <summary>The size and the file system.</summary>
    public string Kind => $"{Volume.Size}, {Volume.FileSystem}";
}
