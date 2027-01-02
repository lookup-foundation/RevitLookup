The section **Revit** contains the objects of the running application.
They don't belong to a document, for example the ribbon, the registered updaters, and the external services.
To open the section, press Ctrl+2.

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/revit-dark.png">
    <img alt="The tree of the section Revit and the members of the Application object" src="images/revit-light.png">
</picture>

## Objects of the tree

| Row                                                               | Contents                                                                                  |
|-------------------------------------------------------------------|-------------------------------------------------------------------------------------------|
| **Application**, **UIApplication**, **UIControlledApplication**    | The objects that an add-in receives from Revit.                                           |
| **UI components**                                                 | The tabs, the panels, and the buttons of the ribbon.                                      |
| **Commands**                                                      | The commands that an add-in can start with `PostCommand`.                                 |
| **Performance adviser**                                           | The rules that find problems in a document.                                               |
| **Updaters**                                                      | The updaters that add-ins registered.                                                     |
| **Schemas**                                                       | The schemas of Extensible Storage in the memory of Revit.                                 |
| **External services**                                             | The services and their servers.                                                           |

The section has the same [list of members](Member-explorer#read-the-members) as the section **Model**.
The search finds an object by its name, for example `Modify` finds a tab of the ribbon.
For a schema, it also accepts the GUID.

## Start a command of Revit

1. Open the branch **Commands** and select a command.
2. Select **Run in Revit** in the details.

Revit starts the command after the active tool closes.
The button isn't available if Revit can't start the command at this moment.

## Check a model

1. Open the branch **Performance adviser**.
2. Select the branch to use all rules, or select one rule.
3. Select **Check the Model** in the details.

RevitLookup runs the rules in the active document and opens the found problems.

## See also

* [Member explorer](Member-explorer) — the list and the details.
* [Modules](Modules) — the assemblies of the add-ins.
* [Events and profiler](Events-and-profiler) — the events that Revit raises in the session.
