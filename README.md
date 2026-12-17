# Notepad++ Workspace Manager

Open project folders in separate, persistent Notepad++ instances from File Explorer. Each workspace opens with the project root expanded and stores its settings and session files outside the project folder.

This is an independent Windows companion utility. It is not a Notepad++ plugin and is not an official Notepad++ product.

## Requirements

- Windows
- Notepad++ installed
- .NET Framework 4.x runtime

## Install

1. Download `NotepadPlusPlusWorkspaceInstaller-1.0.1.exe` from the project's GitHub Release.
2. Double-click the installer and choose **Install**. No PowerShell command or administrator permission is needed.
3. In File Explorer, right-click a project folder and choose **Open with Notepad++**. On Windows 11, the entry may be under **Show more options**.

The installer is a single executable. It contains the workspace launcher, copies it into `%LOCALAPPDATA%\Notepad++ Workspaces`, and registers the File Explorer entries for the current Windows user. It does not need the source folder or a separate `Workspace.exe` beside it.

## How it works

- Each project folder opens in its own Notepad++ instance. Opening that folder again activates its existing instance.
- The project root is expanded in Notepad++'s Folder as Workspace panel. Nested folders are left for you to expand as needed.
- Each folder has a separate profile under `%LOCALAPPDATA%\Notepad++ Workspaces\Profiles`.
- Profile settings and session files stay outside the project folder.
- The Explorer entries work when right-clicking a folder or empty space inside a folder.

Do not double-click the installed `Workspace.exe` directly; it needs File Explorer to pass it a folder path.

## Build from source

From the repository folder, run `scripts\build-installer.cmd` (double-click it, or run it from Command Prompt). It creates:

`release\NotepadPlusPlusWorkspaceInstaller-1.0.1.exe`

The build uses the .NET Framework 4.x C# compiler. If `release\Workspace.exe` is missing, the build script first builds it from `src\Workspace.cs`. The installer then bundles the launcher and the Notepad++ icon.

Building is only needed to make a new installer from the source. To install, download and run the release EXE instead.

To build only the launcher, run `scripts\build-release.cmd`. To install from a source checkout without the standalone installer, double-click `scripts\install.cmd`.

## Uninstall

From a source checkout, double-click `scripts\uninstall.cmd`. It removes the Explorer entries and installed launcher but keeps `%LOCALAPPDATA%\Notepad++ Workspaces\Profiles` so saved sessions remain available. Delete that `Profiles` folder manually only if you also want to erase workspace data.

## Release asset

Upload only `release\NotepadPlusPlusWorkspaceInstaller-1.0.1.exe` as the GitHub Release asset. `Workspace.exe` is embedded inside the installer, so it does not need to be uploaded separately. Generated executables are ignored by Git.

## Repository layout

- `src\Workspace.cs` - workspace launcher source.
- `src\Installer.cs` - standalone graphical installer source.
- `assets\NotepadPlusPlus.ico` - icon used by the launcher and installer.
- `scripts\build-release.cmd` - builds the launcher executable.
- `scripts\build-installer.cmd` - builds the installer and embeds the launcher.
- `scripts\install.cmd` and `scripts\install.ps1` - source-checkout installation path.
- `scripts\uninstall.cmd` and `scripts\uninstall.ps1` - removes installation while preserving profiles.
- `release\` - generated executables; the binaries are not committed to Git.

## License and third-party asset

The original source code and documentation are licensed under the MIT License; see [LICENSE](LICENSE). You may use, modify, redistribute, sublicense, and sell those parts, provided the copyright and permission notice are included.

The bundled `assets\NotepadPlusPlus.ico` is a third-party Notepad++ icon and is excluded from the MIT grant. Its upstream resource file declares GPL-3.0-or-later terms. See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for the source and notice. The installer EXE embeds this icon, so redistribution of the EXE must also respect the icon's upstream terms.

This utility is independent and is not affiliated with or endorsed by Notepad++.
