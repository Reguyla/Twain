# Installing Twain on Windows

## Quick installation

1. Open the [latest Twain release](https://github.com/Reguyla/Twain/releases/latest).
2. Expand **Assets** beneath the release description if the downloads are collapsed.
3. Download **Twain-win-Setup.exe**.
4. Close any running copy of Twain, then double-click the downloaded installer and allow installation to finish.
5. Launch **Twain** from the Windows Start menu or the installed shortcut.
6. Open **About Twain** to confirm the installed version.

**Use the installer for normal use. Downloading source code or extracting an archive is not a substitute for installing Twain.**

## What you need

- A Windows computer capable of running x64 applications. The currently distributed installer targets Windows x64; it is not a macOS or Linux installer.
- An internet connection to download Twain, connect to a wiki, and check for updates.
- A wiki account with the permissions required for your intended editing tasks.

The Windows release includes its .NET runtime. You do not need Visual Studio, the .NET SDK, or a separate .NET installation.

## Which download should I choose?

| Release asset | Purpose |
| --- | --- |
| **Twain-win-Setup.exe** | **Choose this to install Twain.** |
| Twain-win-Portable.zip | Alternative archive for specialized use. It does not perform installation. Uninstalled operation has limitations, including update checks; use Setup for the supported normal installation workflow. |
| Twain-<version>-full.nupkg | Package used by the updater. Do not open it as an installer. |
| Twain-<version>-delta.nupkg | Incremental package used by the updater. Do not open it as an installer. |
| RELEASES, releases.win.json, assets.win.json | Update metadata. You do not need to download these manually. |
| Source code (zip) / Source code (tar.gz) | Developer source files, not an installed application. |

**You only need Twain-win-Setup.exe. You do not need to download all the release assets.**

## First launch

1. Open the installed Twain application.
2. Open **Profiles** to create or select a profile and log in to your wiki.
3. Review the selected wiki and your processing preferences before editing.
4. If you have an existing Twain settings file, use **Open settings** to load it.

Installing Twain does not grant wiki editing permissions or bypass a wiki's account restrictions.

## Updating an existing installation

Twain checks for updates at startup. You can also open **About Twain** and select **Check for Updates**.

When an update is available:

1. Review the release notes if desired.
2. Finish or stop active editing, processing, and list-generation operations.
3. Choose **Update** or **Download and Install**, then accept the restart confirmation when ready.
4. Allow the download and restart to finish.
5. Check **About Twain** to confirm the new version.

Settings and profiles should remain available after an update. Keep a backup of important settings files.

The permanent **Release notes** button in About shows notes for the installed version.

## Troubleshooting

### I extracted the ZIP and Twain opens, but updating fails

An extracted copy may launch without being installed. If Twain reports that an operation cannot be performed because the application is not installed, close that copy and install using **Twain-win-Setup.exe**. Then launch Twain from the Start menu or installed shortcut.

### I downloaded a .nupkg, JSON file, or source-code archive

Return to the release's **Assets** section and download **Twain-win-Setup.exe** instead.

### Windows displays an unknown-publisher or application-reputation warning

Current release packages are unsigned, so Windows may display a warning. Confirm that the file came from the official **Reguyla/Twain** GitHub release. Follow your organization's software-installation policy; contact your administrator if installation is blocked.

### Twain opens an older version

Close all copies, then launch Twain from the installed Start menu entry. Check that you are not opening an old executable from an extracted folder or a development build directory.

### Installation or startup fails

Record the error message and the release version. Report the issue through the [Twain issue tracker](https://github.com/Reguyla/Twain/issues), or use **About → Report a bug** if Twain opens.
