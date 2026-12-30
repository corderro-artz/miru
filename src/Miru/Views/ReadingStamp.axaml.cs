using Avalonia.Controls;

namespace Vaporsoft.Miru.Views;

/// <summary>The last reading time, or why no new readings are shown in the tray tools.</summary>
public sealed partial class ReadingStamp : Panel
{
    /// <summary>Loads the status labels.</summary>
    public ReadingStamp() => InitializeComponent();
}
