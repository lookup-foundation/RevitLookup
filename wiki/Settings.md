The section **Settings** contains the settings of RevitLookup.
Each version of Revit has separate settings.
To open the section, press Ctrl+6.

A change takes effect immediately.
**Restore Defaults** returns the initial settings of the open page.

## General

| Setting                                                            | Default                                              | Effect                                                                                            |
|--------------------------------------------------------------------|------------------------------------------------------|---------------------------------------------------------------------------------------------------|
| **Theme**                                                          | **Sync with Revit**, or **Sync with OS** before Revit 2024 | **Sync with Revit** uses the theme of Revit. **Light** and **Dark** select one theme.             |
| **Background**                                                     | **Solid**                                            | Fills the space around the panels with a color, or with the effect **Blur**, **Acrylic**, or **Mica** of Windows. |
| **Windows accent color**                                           | On                                                   | Uses the accent color of Windows for buttons, links, and the selection.                           |
| **Always on top**                                                  | On                                                   | Shows the window in front of Revit when you click in Revit.                                       |
| **Remember the window size and position**                          | Off                                                  | Opens the window at its last position and with its last size.                                     |
| **Button on the Modify tab**                                       | Off                                                  | Adds the button **Inspect Selection** to the tab **Modify** of Revit.                             |
| **Unit system**                                                    | **Project units**                                    | Shows quantities in the units of the project, or in **Metric** or **Imperial** units. A number that you [enter](Member-values#edit-a-value) has the same unit. |
| **Rounding**                                                       | **All**                                              | Shows all digits, or rounds a number to 2, 3, or 6 decimal places.                                |

The rounding changes only the text in the window.
A copied value has all digits.

## Geometry

The pages under **Geometry** select the colors and the sizes of the shapes that RevitLookup draws in Revit.
The page [Visualization](Visualization#change-the-colors-and-the-sizes) describes them.

## MCP Server, Command Line, and Shortcuts

These pages have no settings of the window:

- **MCP Server** adds RevitLookup to the [AI clients](MCP-server) on the computer.
- **Command Line** shows the [commands](Command-line) and the path of the program.
- **Shortcuts** lists the [keyboard shortcuts](Keyboard-shortcuts).

## Settings in other places

The window also saves the following selections:

- The [pinned members](Member-explorer#read-the-members).
- The layout of the [comparison](Compare-objects).
- The [recorded events](Events-and-profiler#select-the-recorded-events).
- The visibility of the details and the height of the bottom panel.

The panel **Filter** of the members has no saved settings.
A new window starts with the defaults.

## Files of the settings

RevitLookup stores its files in two folders:

| Files    | Folder                                                                 |
|----------|------------------------------------------------------------------------|
| Settings | `%AppData%\LookupFoundation\RevitLookup\<version of Revit>\Settings`   |
| Logs     | `%LocalAppData%\LookupFoundation\RevitLookup\Logs`                     |

To copy the settings to another computer, close Revit and copy the folder **Settings**.
If a file is damaged, RevitLookup uses the defaults.

At the first start in a new version of Revit, RevitLookup copies the settings of the newest earlier version.
The page [From the previous version](From-the-previous-version#settings) describes the first start after an update from RevitLookup 2027.0.4 or earlier.

## See also

* [Versions](Versions#installed-files) — the folders of the program.
* [Troubleshooting](Troubleshooting#find-the-logs) — how to use the logs.
