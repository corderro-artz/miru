# Miru

A desktop app that shows what is in a computer: its hardware, its load and its processes. It runs on Windows, Linux and macOS, and it is built with [Avalonia](https://avaloniaui.net) on the [Vaporsoft design system](https://github.com/vaporsoft-dev/design-system).

The [Akira library](https://github.com/vaporsoft-dev/akira) reads the values. A value that the system does not give is left out, and the app says why. Nothing leaves the computer.

## Run it

Use the self-contained archive for your operating system. The first Miru build is **0.1.0-alpha**. The four supported packaging targets are Windows x64, Linux x64, and macOS on Intel or Apple silicon. No system-wide .NET installation is needed to run an archive.

- **Windows:** extract the entire ZIP, then open **Miru/Miru.exe**. This is a portable, unsigned build, not an installer.
- **Linux:** extract the tarball and run **Miru/Miru** in a graphical session. For an optional per-user applications-menu launcher run **python3 Miru/desktop.py**; pass **--remove** before moving or removing that copy.
- **macOS:** use the archive for your CPU, then move **Miru.app** into Applications. The build is ad-hoc signed, not Developer ID signed or notarized. Local verification on Windows or Linux does not establish that macOS notifications, Gatekeeper or login startup work.

The main window opens at up to 1440 × 920 device-independent pixels, fitting the primary reported working area when possible and retaining a 1280 × 720 minimum. Overview switches between Device inventory, Load and Volumes by wheel or page dots; use the finite numbered selectors for overflow without vertical scrolling.

To remove a portable build, first turn off start-at-sign-in if enabled, remove any Linux menu entry, then quit Miru. If a desktop does not show a tray icon, relaunch Miru normally to show its existing window, turn off **Keep running in the tray** in Settings > Background, and close the window. Once it has quit, remove the extracted folder or app. Your settings and saved snapshots are separate and remain intact.

## Build

Use the .NET 10 SDK, Git and Python 3.13 or later. From the repository root, run these commands in a fresh checkout.

```sh
python scripts/prepare_akira.py
dotnet build Miru.slnx -c Release -warnaserror -p:RestoreAdditionalProjectSources="$PWD/artifacts/feed"
dotnet test Miru.slnx -c Release --no-build
```

Miru uses Vaporsoft.DesignSystem.Avalonia 0.12.0-alpha from NuGet. The four Akira packages are pinned to 1.0.0-beta.4. The script builds them from [the merged Akira commit](https://github.com/vaporsoft-dev/akira/commit/919e3d1a0f1d868b0823b164a7a85a1d94475673) in a local feed. Set `NUGET_PACKAGES` to a fresh directory for the build. The app displays its own version, Akira and the design system under Settings > About.

## Settings and snapshots

Miru keeps settings in `Miru/settings.json` under `%APPDATA%` on Windows, `~/.config` on Linux and `~/Library/Application Support` on macOS. To copy settings from the earlier Akira desktop app, start Miru with `--import-akira-settings` before your first settings change. The import preserves the old file, respects an existing Miru profile and leaves sign-in registration to you.

Miru saves daily JSON snapshots while reading is active. Choose a different schedule or folder in Settings > Snapshots. The default folder is `Miru/Snapshots` under `%LOCALAPPDATA%` on Windows, `~/.local/share` on Linux and `~/Library/Application Support` on macOS.

The Snapshots page reads both `akira-*.json` and `miru-*.json` in the selected folder. With the default folder selected it also reads the old `Akira/Snapshots` folder. Both prefixes use the same JSON reader and UTC dates. Miru saves new files with the `miru-` prefix, and scheduled cleanup only removes Miru files. The earlier desktop app lists only files beginning with `akira-`.

The reader supports Akira 1.0.0-beta.2 through 1.0.0-beta.4 snapshots, including older files with hidden numeric identifiers. It rejects incompatible formats. By default Miru hides serial numbers, hardware addresses, process command lines and environment values. Startup commands, service paths, computer and user names can still appear in saved files.

## Test a package

```sh
python packaging/package.py win-x64 --feed artifacts/feed
python packaging/smoke.py artifacts/Miru-0.1.0-alpha-win-x64.zip
```

Use `linux-x64` for Linux and `osx-x64` or `osx-arm64` on a Mac. The smoke test runs the extracted app twice with an isolated profile. For manual review, pass `--temporary-profile --review-snapshots "absolute-folder"` to the executable. Only manual saves write there. Set `MIRU_SCREENSHOTS` to keep test renders in both themes. Set `MIRU_NATIVE_DISPLAY_QA=1` to check displays on a connected desktop.

## How it is organized

| Folder in `src/Miru` | What is in it |
| --- | --- |
| `Models` | What Miru shows. `HardwareCatalog.cs` holds every kind of hardware and its values |
| `Naming` | Typed device-name rules, original query values, visibility and repetition rules |
| `Reading` | When the library reads, what is worth an alert, and the saved snapshots |
| `ViewModels` | The pages. `Settings/AppSettings.cs` holds every setting and the page it is on |
| `Views` | The windows and pages |

Controls, styles, colors, icons, fonts and window frames come from the `Vaporsoft.DesignSystem.Avalonia` package. Miru handles selection, navigation and responsive paging.

To show another value, add a line to its kind in `HardwareCatalog`. The page, the search and the settings for names and privacy then include it.

To add a setting, add a property to `AppSettings` and an entry on one of its pages. The search, the summary in the sidebar, the reset button and the settings file then include it. The name of the property is its name in the file, so renaming it loses what the user chose.

## License

[MIT](LICENSE)
