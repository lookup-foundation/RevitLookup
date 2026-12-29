RevitLookup is an open-source add-in for Autodesk Revit that shows the objects of the Revit API while Revit runs.
It reads the members of any object, for example the type of a wall, the faces of a floor, or the updaters of the session.
Developers of add-ins use it to find the class, the member, or the parameter that contains a value.

The following picture shows a wall in the window:

![The window of RevitLookup with a wall: the tree of the model, the members of the wall, and the details with its layers](images/window-light.png)

## Get started

1. [Install RevitLookup](Versions#installation) for your version of Revit.
2. Start Revit, open a project, and select a wall.
3. Press F12.
4. Click the value of `WallType` in the list of the members.

The window shows the members of the wall type.
To return to the wall, press Backspace.

## Parts

RevitLookup has three parts that read the same model:

| Part                             | Use                                                                                |
|----------------------------------|------------------------------------------------------------------------------------|
| [The window](Member-explorer)    | Browse the model and the application, compare elements, and see the raised events. |
| [The command line](Command-line) | Find, read, and change elements from a terminal.                                   |
| [The MCP server](MCP-server)     | Give an AI client the same commands as tools.                                      |

The add-in runs inside Revit and reads the values.
The window is a separate process and closes together with Revit.

## Sections of the window

The bar on the left side of the window opens a section:

| Section       | Shortcut | Contents                                                                                        |
|---------------|----------|-------------------------------------------------------------------------------------------------|
| **Model**     | Ctrl+1   | The elements of the open documents and their [members](Member-explorer).                        |
| **Revit**     | Ctrl+2   | The application, the ribbon, the commands, and other [objects of the session](Revit-session).   |
| **Reference** | Ctrl+3   | The [identifiers of the Revit API](Reference), for example `BuiltInParameter`.                  |
| **Modules**   | Ctrl+4   | The [assemblies](Modules) that Revit loaded.                                                    |
| **Revit.ini** | Ctrl+5   | The [configuration file](Revit-ini-file-editor) of Revit.                                       |
| **Settings**  | Ctrl+6   | The [settings](Settings) of RevitLookup.                                                        |
| **About**     | Ctrl+7   | The version, its release notes, and the [update](Versions#update-revitlookup).                  |

## See also

* [From the previous version](From-the-previous-version) — the new place of each tool of RevitLookup 2027.0.4 and earlier.
* [Troubleshooting](Troubleshooting) — the messages of the window and the command line.
* [Contributing](https://github.com/lookup-foundation/RevitLookup/blob/main/CONTRIBUTING.md) — the build, the tests, and the emulated Revit for development.
