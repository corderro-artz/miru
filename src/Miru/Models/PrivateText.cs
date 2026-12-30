using System.Text.RegularExpressions;

namespace Vaporsoft.Miru.Models;

/// <summary>Hides identifiers inside other texts. Windows writes them in paths, ports and names.</summary>
public static partial class PrivateText
{
    /// <summary>What takes the place of a hidden value.</summary>
    public const string Hidden = "Hidden";

    /// <summary>Hides the identifiers in a text: accounts, volumes and hardware addresses.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text without them.</returns>
    public static string Mask(string text) => Identifier().Replace(text, Hidden);

    /// <summary>Finds the SID of an account, an embedded GUID, or a hardware address.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"S-1-5-21(-\d+)+|(?<![0-9a-f])[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}(?![0-9a-f])|\b([0-9a-f]{2}[:-]){5}[0-9a-f]{2}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Identifier();
}
