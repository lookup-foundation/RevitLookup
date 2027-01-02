The window of RevitLookup has a new design and runs in a separate process.
Most tools of the page **Dashboard** became rows of one tree.
The following tables list each tool of RevitLookup 2027.0.4 and earlier and its current place.

## What changes after the update

- The installer replaces the installed version for the same version of Revit and the same users.
- The window opens as a separate process with its own entry in the taskbar.
  It closes together with Revit.
- A command of the ribbon opens the objects in the existing window.
  In the previous version, each command opened another window.
- F12 opens the selected elements.
  The shortcut SS of the tab **Modify** is deleted.
- Esc doesn't close the window.
  It cancels a pick, a reading, or a search.
- The settings are in another folder.
  The first start [copies them](#settings).
- The installer adds the command [`revitlookup`](Command-line) and the [MCP server](MCP-server).

## Commands of the ribbon

| Previous command         | Current place                                                                             |
|--------------------------|-------------------------------------------------------------------------------------------|
| **Dashboard**            | **Open RevitLookup**. A click on the button **RevitLookup** also opens the window.        |
| **Snoop Selection**      | **Inspect Selection** or F12. If the selection is empty, it opens the active view in place of the elements of the view. |
| **Snoop Active view**    | **Inspect Active View**.                                                                  |
| **Snoop Document**       | **Inspect Document**.                                                                     |
| **Snoop Database**       | Deleted. The [tree](Member-explorer#find-an-object-in-the-tree) of the section **Model** shows all elements. |
| **Snoop Face**           | **Pick Face**.                                                                            |
| **Snoop Edge**           | **Pick Edge**.                                                                            |
| **Snoop Point**          | **Pick Point**.                                                                           |
| **Snoop Linked element** | **Pick Linked Element**.                                                                  |
| **Search Elements**      | Deleted. The [search](Search-elements) is above the tree: press Ctrl+K.                   |
| **Event monitor**        | Deleted. **Events** is a [tab at the bottom](Events-and-profiler#events) of the window.   |
| **Snoop Selection** on the tab **Modify** | **Inspect Selection** on the same tab, if you select it in the [settings](Settings#general). |

## Dashboard

| Previous card                                              | Current place                                                                                   |
|------------------------------------------------------------|-------------------------------------------------------------------------------------------------|
| **Active View**                                            | **Model**: the row with the text **Active view** under the document.                            |
| **Active Document**                                        | **Model**: the first row of the tree with the name of the file.                                 |
| **Database**                                               | **Model**: the groups **Category**, **Level**, and **Class**.                                   |
| **Application**, **UI Application**, **UI Controlled Application** | [**Revit**](Revit-session): the rows **Application**, **UIApplication**, and **UIControlledApplication**. |
| **Selection**                                              | The window [follows the selection](Member-explorer#follow-the-selection-of-revit) of Revit.     |
| **Linked Element**, **Face**, **Edge**, **Point**, **Sub-Element** | The menu [**Pick in Revit**](Member-explorer#pick-in-revit) above the tree.             |
| **Dependent Elements**                                     | The member `GetDependentElements()` of an element.                                              |
| **Component Manager**                                      | **Revit** > **UI components**.                                                                  |
| **Performance Advisor**                                    | **Revit** > **Performance adviser**.                                                            |
| **Updaters**, **Schemas**                                  | The branches with the same names in the section **Revit**.                                      |
| **Services**                                               | **Revit** > **External services**.                                                              |
| **Built-In Parameters**, **Built-In Categories**, **Forge Schema** | The section [**Reference**](Reference).                                                 |
| **Postable Commands**                                      | **Revit** > [**Commands**](Revit-session#start-a-command-of-revit).                             |
| **Search elements**                                        | The [search](Search-elements) above the tree.                                                   |
| **Event monitor**                                          | The tab [**Events**](Events-and-profiler#events).                                               |
| **Revit settings**                                         | The section [**Revit.ini**](Revit-ini-file-editor).                                             |
| **Modules**                                                | The section [**Modules**](Modules).                                                             |

## Members and values

| Previous function                                       | Current place                                                                                                 |
|---------------------------------------------------------|---------------------------------------------------------------------------------------------------------------|
| A click on a value opens a new window                   | A click opens the value in the same window. Ctrl+Click opens a new window.                                    |
| A click with Ctrl on a row of the tree opens a new window | Shift+Enter, or **Open in New Window** in the menu. A click with Ctrl adds the row to the selection.          |
| The search in the members                               | The search also finds values. The tree has a separate search. The text remains when you open the next object. |
| The search of elements by several words                 | A space separates only IDs. `Level 1` finds the names that contain this text. Separate two names with a comma. |
| The menu **Show**: **Fields**, **Non-public**, **Static**, **Root**, **Unsupported** | The panel **Filter** above the list: **Fields**, **Non-public members**, **Static members**, **Members of System.Object**, **Methods with parameters**. |
| The menu **Show**: **Events**, **Extensions**            | The list **All members** above the members.                                                                   |
| The columns **Time** and **Memory**                     | The tab [**Profiler**](Events-and-profiler#profiler).                                                         |
| The state **Awaiting**                                  | [**Not evaluated**](Member-values#states-of-a-value).                                                          |
| **Evaluate** (F8)                                       | **Evaluate** (Enter). F8 evaluates the member again. The window also [calls methods with arguments](Member-values#call-a-method-with-arguments). |
| **Evaluate with transaction** (Alt+F8)                  | **Evaluate in a Transaction** (Alt+F8).                                                                       |
| **Copy** (Ctrl+C): the name and the value               | **Copy** > **Name and Value** in the menu.                                                                    |
| **Copy value** (Ctrl+Shift+C)                           | **Copy Value** (Ctrl+C).                                                                                      |
| **Edit value** (F2) of a parameter                      | [**Edit**](Member-values#edit-a-value) (F2) in the row of the value. It also changes properties and [several objects](Compare-objects#edit-a-value-of-several-objects). |
| **Delete** of an element                                | [**Delete**](Member-explorer#delete-an-element) with a confirmation.                                          |
| **Select** (F6), **Show** (F7)                          | **Select in Revit** (F6), **Show in Revit** (F7).                                                             |
| **Visualize** (F8)                                      | [**Show in Revit**](Visualization) below the picture in the details.                                         |
| A shape disappears with the window of its visualization | The shape remains in Revit until you hide it.                                                                 |
| The colors and the sizes in the window of a visualization | **Settings** > **Geometry**, or **Graphic Display Options** below the picture.                              |
| **Help** (F1)                                           | **External Documentation** (F1). The search in DuckDuckGo is deleted: F1 opens only an existing page.         |

## Units, commands, modules, and Revit.ini

| Previous function                                      | Current place                                                       |
|--------------------------------------------------------|---------------------------------------------------------------------|
| **Explore members** of a unit                          | **Open Members** in the section **Reference**.                      |
| **Execute** (Ctrl+X) of a postable command             | **Run in Revit** in the details. The shortcut is deleted.           |
| **Module directory**                                   | **Open Folder** in the section **Modules**.                         |
| **Show only user settings** in **Revit settings**      | **Enabled** above the table of the section **Revit.ini**.           |
| **Proceed with caution** before **Revit settings**     | Deleted. RevitLookup [copies the file](Revit-ini-file-editor#change-an-entry) before the first change. **Undo** reverts the changes. |

## About

| Previous element                       | Current place                                                                    |
|----------------------------------------|----------------------------------------------------------------------------------|
| **Check for updates**                  | **Check for Updates**. The check also runs when Revit starts.                    |
| **Download & Install**                 | **Download**, and then **Install**. The installation starts after Revit closes.  |
| **Source repository on GitHub**        | **Source Code**.                                                                 |
| **Contact Us**                         | **Report a Problem**.                                                            |
| **Powered by open-source software**    | **Third-Party Software…**.                                                       |
| **Project website**, the copyright, and the author | Deleted.                                                             |

## Settings

The first start for a version of Revit copies the following settings from the previous version of RevitLookup:

| Previous setting                      | Current setting                                                                              |
|---------------------------------------|----------------------------------------------------------------------------------------------|
| **Theme**                             | **Theme**. **Auto** and the deleted theme **High contrast** become **Sync with Revit**, or **Sync with OS** before Revit 2024. |
| **Background effect**                 | **Background**. No effect becomes **Solid**.                                                 |
| **Restore window size**               | **Remember the window size and position**, with the last size.                               |
| **Interaction panel in a Modify tab** | **Button on the Modify tab**.                                                                |
| The colors and the sizes of the shapes | **Geometry**. The sizes change from inches to millimeters and to the nearest step of the slider. |

RevitLookup reads the previous files and doesn't change them:

| Version  | Folder of the settings                                                |
|----------|-----------------------------------------------------------------------|
| Previous | `%AppData%\RevitLookup\<version of Revit>\Settings`                   |
| Current  | `%AppData%\LookupFoundation\RevitLookup\<version of Revit>\Settings`  |

The following settings are deleted:

- **Smooth navigation**: the window has no animation between its pages.
- **Hardware graphics acceleration**: the window is outside the process of Revit and selects the renderer itself.
- **Reset setting**: each page of the settings has **Restore Defaults**.
- The filter of the members: a new window starts with the [defaults](Member-explorer#read-the-members).

## See also

* [Member explorer](Member-explorer) — the current window.
* [Keyboard shortcuts](Keyboard-shortcuts) — all shortcuts of the current version.
* [Versions](Versions#update-revitlookup) — the update of RevitLookup.
