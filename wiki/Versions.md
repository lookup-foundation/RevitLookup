RevitLookup has a separate installation for each version of Revit.
You can install it for several versions on one computer.

## Supported versions

| Version of Revit | Release                                                                                                              |
|------------------|----------------------------------------------------------------------------------------------------------------------|
| 2021–2027        | [The latest release](https://github.com/lookup-foundation/RevitLookup/releases/latest)                               |
| 2015–2020        | [2023.1.0-EOL](https://github.com/lookup-foundation/RevitLookup/releases/tag/2023.1.0-EOL), the last release for them |

The first number of a version of RevitLookup is the version of Revit.
For example, RevitLookup 2025.1.0 works only in Revit 2025.

## Installation

Each method installs the add-in and its window.
The following table compares the methods:

| Method                          | Versions of Revit     | Users           | Command `revitlookup` | Update from the window |
|---------------------------------|-----------------------|-----------------|-----------------------|------------------------|
| [WinGet](#winget-recommended)   | One or all            | Current or all  | Yes                   | Yes                    |
| [Installer](#manual)            | One                   | Current or all  | Yes                   | Yes                    |
| [AppBundle](#appbundle)         | All                   | Current         | By its full path      | No                     |

An installation for all users requires administrator rights.

### WinGet (recommended)

To install RevitLookup for the current user, replace `2027` with your version of Revit:

```powershell
winget install LookupFoundation.RevitLookup.2027
```

To install it for all users:

```powershell
winget install LookupFoundation.RevitLookup.2027 --scope machine
```

To install it for every supported version of Revit, use a [WinGet configuration](https://learn.microsoft.com/windows/package-manager/configuration/):

```powershell
winget configure -f https://raw.githubusercontent.com/lookup-foundation/RevitLookup/main/.config/winget/configuration.winget --accept-configuration-agreements
```

### Manual

1. Open the [latest release](https://github.com/lookup-foundation/RevitLookup/releases/latest).
2. Download the installer with your version of Revit in its name:
   - `RevitLookup-<version>-SingleUser.msi` installs RevitLookup for the current user.
   - `RevitLookup-<version>-MultiUser.msi` installs RevitLookup for all users.
3. Close Revit of this version.
4. Run the installer.

The installer has one optional component, **Command line and MCP server**.
By default, it is selected and adds the command [`revitlookup`](Command-line) to `PATH`.
An update preserves your selection.

### AppBundle

A bundle contains RevitLookup for every supported version of Revit.
Install it with the [AppBundleTool](https://www.nuget.org/packages/ricaun.AppBundleTool):

```powershell
AppBundleTool -a https://github.com/lookup-foundation/RevitLookup/releases/latest/download/RevitLookup.bundle.zip -i
```

The bundle doesn't add the command `revitlookup` to `PATH`.
To see its full path, open **Settings** > **Command Line** in the window.

## Update RevitLookup

RevitLookup searches for a new release when Revit starts.
If a release exists, the icon of the section **About** has a dot.

1. Open **About** and select **Download**.
2. Select **Install**.
3. Close each open Revit of this version.

The installation starts after the last Revit of this version closes.
Until then, **Cancel** stops it.
The section also shows the notes of the new release before the download.

In a bundle, **About** has the button **Open Release Page** in place of **Download**.
Download the new bundle from this page.

To update RevitLookup with WinGet, close Revit and run:

```powershell
winget upgrade LookupFoundation.RevitLookup.2027
```

## Installed files

The installer copies the files to the following folders:

| Files                 | Current user                                            | All users                                                                                                                      |
|-----------------------|---------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------|
| Add-in and window     | `%AppData%\Autodesk\Revit\Addins\<version of Revit>`    | `%ProgramData%\Autodesk\Revit\Addins\<version of Revit>`<br>In Revit 2027: `%ProgramFiles%\Autodesk\Revit\Addins\2027`          |
| Command `revitlookup` | `%LocalAppData%\Programs\LookupFoundation\RevitLookup`  | `%ProgramFiles%\LookupFoundation\RevitLookup`                                                                                  |

The [settings](Settings#files-of-the-settings) are in a separate folder.

## Remove RevitLookup

Open **Installed apps** in the settings of Windows and uninstall the entry **RevitLookup for Revit 2027**.
Each version of Revit has a separate entry.

To uninstall one version with WinGet:

```powershell
winget uninstall LookupFoundation.RevitLookup.2027
```

To uninstall every version:

```powershell
winget configure -f https://raw.githubusercontent.com/lookup-foundation/RevitLookup/main/.config/winget/configuration-uninstall.winget --accept-configuration-agreements
```

To uninstall the bundle:

```powershell
AppBundleTool -a RevitLookup -u
```

## See also

* [From the previous version](From-the-previous-version) — what changes when you update from RevitLookup 2027.0.4 or earlier.
* [Troubleshooting](Troubleshooting#failed-to-install-version-x) — the errors of an update.
* [Releases](https://github.com/lookup-foundation/RevitLookup/releases) — the installers and the notes of each release.
