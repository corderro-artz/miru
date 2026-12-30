using System.Runtime.Versioning;
using System.Security;
using System.Text;
using Microsoft.Win32;
using Vaporsoft.Miru.Models;

namespace Vaporsoft.Miru;

/// <summary>
/// The entry that starts Miru when the user signs in: a value in the registry on Windows, and a file on Linux and macOS.
/// It is only for this user.
/// </summary>
/// <param name="place">The key in the registry, or the path of the file.</param>
public sealed class SignInEntry(string place)
{
    /// <summary>The argument that keeps the window closed.</summary>
    public const string TrayArgument = "--tray";

    /// <summary>The name of the value in the registry.</summary>
    private const string Name = "Miru";

    /// <summary>Where this system looks for such entries.</summary>
    public static string StandardPlace { get; } =
        OperatingSystem.IsWindows() ? @"Software\Microsoft\Windows\CurrentVersion\Run"
        : OperatingSystem.IsMacOS() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", "dev.vaporsoft.miru.plist")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "autostart", "miru.desktop");

    /// <summary>The program that runs now, and its arguments.</summary>
    private static string[] Command => Environment.ProcessPath is not { } program ? []
        : Path.GetFileNameWithoutExtension(program) == "dotnet" ? [program, Path.GetFullPath(Environment.GetCommandLineArgs()[0]), TrayArgument]
        : [program, TrayArgument];

    /// <summary>Adds the entry or takes it away. An entry for a copy of Miru in another folder is replaced.</summary>
    /// <param name="isOn">Whether Miru starts when the user signs in.</param>
    /// <returns>An alert if the system refused the change, or null.</returns>
    public AlertEntry? Set(bool isOn)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                SetValue(isOn ? string.Join(' ', Command.Select(part => $"\"{part}\"")) : null);
            }
            else if (isOn)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(place)!);
                File.WriteAllText(place, OperatingSystem.IsMacOS() ? LaunchAgent(Command) : DesktopEntry(Command));
            }
            else if (File.Exists(place))
            {
                File.Delete(place);
            }

            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return new(StatusKind.Danger, "Start at sign-in could not be changed", exception.Message, DateTime.Now);
        }
    }

    /// <summary>Writes the file for Linux.</summary>
    /// <param name="command">The program and its arguments.</param>
    /// <returns>A desktop entry.</returns>
    internal static string DesktopEntry(IEnumerable<string> command) => $"""
        [Desktop Entry]
        Type=Application
        Name=Miru
        Exec={string.Join(' ', command.Select(Quote))}

        """.ReplaceLineEndings("\n");

    /// <summary>Writes the file for macOS.</summary>
    /// <param name="command">The program and its arguments.</param>
    /// <returns>A property list for launchd.</returns>
    internal static string LaunchAgent(IEnumerable<string> command) => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <plist version="1.0">
        <dict>
          <key>Label</key><string>dev.vaporsoft.miru</string>
          <key>ProgramArguments</key><array>{string.Concat(command.Select(part => $"<string>{SecurityElement.Escape(part)}</string>"))}</array>
          <key>RunAtLoad</key><true/>
        </dict>
        </plist>

        """.ReplaceLineEndings("\n");

    /// <summary>Quotes a part of a command for a desktop entry. The file and the command each need their own backslash.</summary>
    /// <param name="part">The part.</param>
    /// <returns>The part in quotes.</returns>
    private static string Quote(string part)
    {
        var text = new StringBuilder("\"");
        foreach (var character in part)
        {
            text.Append(character switch
            {
                '\\' => @"\\\\",
                '"' or '$' or '`' => $@"\\{character}",
                '%' => "%%",
                _ => character.ToString(),
            });
        }

        return text.Append('"').ToString();
    }

    /// <summary>Writes the value in the registry, or deletes it.</summary>
    /// <param name="command">The command, or null.</param>
    [SupportedOSPlatform("windows")]
    private void SetValue(string? command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(place);
        if (command is null)
        {
            key.DeleteValue(Name, throwOnMissingValue: false);
        }
        else
        {
            key.SetValue(Name, command);
        }
    }
}
