The window of RevitLookup shows the objects of Revit, their members, and the value of each member.
The section **Model** contains the elements of the open documents.
The section **Revit** has the same layout and contains the [objects of the session](Revit-session).

The following picture shows the property `Width` of a wall:

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/window-member-dark.png">
    <img alt="The tree of the model, the members of a wall, and the details of the property Width" src="images/window-member-light.png">
</picture>

The window has three parts:

- The tree on the left side shows the objects.
- The list in the middle shows the members of the selected object.
- The details on the right side describe the selected row.
  To show or hide them, press F4.

## Open the window

The button **RevitLookup** is on the tab **Add-Ins**.
A click on the button opens the window with its last content.
The menu of the button has the following commands:

| Command                                                                                      | Opens                                                                            |
|----------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------|
| **Open RevitLookup**                                                                         | The window with its last content. The command also works without an open document. |
| **Inspect Selection** (F12)                                                                  | The selected elements, or the active view if the selection is empty.             |
| **Inspect Active View**                                                                      | The active view.                                                                 |
| **Inspect Document**                                                                         | The active document.                                                             |
| **Pick Face**, **Pick Edge**, **Pick Point**, **Pick Subelement**, **Pick Linked Element** | The object that you pick in the model.                                           |

If another command already has the shortcut F12, RevitLookup doesn't replace it.
You can assign another shortcut to **Inspect Selection** in the dialog **Keyboard Shortcuts** of Revit.

If you close the window, RevitLookup hides it.
The next command shows it again with the same content.

## Find an object in the tree

The tree groups the elements of the model by **Category**, **Level**, or **Class**.
To find an element by its name or ID, press Ctrl+K and enter the text.
The page [Search elements](Search-elements) describes the search.

If you select several rows, the list compares them:

- To add a row to the selection, click it with Ctrl.
- To select all objects of a group, click the group.

The page [Compare objects](Compare-objects) describes the comparison.

The tree shows each change of the model.
For example, a wall that you draw in Revit appears in the tree.

### Follow the selection of Revit

By default, the window opens the elements that you select in Revit.
To stop this, turn off **Follow the selection of Revit** above the tree.
An empty selection in Revit doesn't change the window.

### Pick in Revit

The button **Pick in Revit** above the tree opens a menu with **Face**, **Edge**, **Point**, **Subelement**, and **Linked Element**.
For example, to see the area of one face of a wall:

1. Select **Pick in Revit** > **Face**.
2. Click the face in the view of Revit.

The list shows the members of the face, for example `Area`.
To cancel the pick, press Esc or select **Cancel** in the window.

## Read the members

The list groups the members by the class that declares them.
For a wall, the groups are `Wall`, `HostObject`, and `Element`.
The icon of a row shows the kind of the member, for example a property, a method, or an [extension](extensions).

The commands above the list limit its rows:

| Command             | Shortcut | Effect                                                                                                                                    |
|---------------------|----------|-------------------------------------------------------------------------------------------------------------------------------------------|
| **All members**     |          | Shows the members of one kind: **Properties**, **Methods**, **Events**, or **Extensions**.                                                |
| **Search members**  | Ctrl+F   | Shows the members with the text in their name or value. The text remains when you open the next object.                                   |
| **Filter and sort** |          | Shows more members, for example **Fields** and **Non-public members**. The panel also contains the order of the rows.                      |

By default, the panel **Filter** hides the fields, the non-public members, the methods with parameters, and the members of `System.Object`.

To see a member at the top of the list for each object, select **Pin** at the end of its row.
The page [Member values](Member-values) describes the values, their edit, and the evaluation of a method.

## Read the details

The details of an object contain its class, its base types, and a picture, for example the layers of a wall or the boundary of a room.
**Exceptions** lists the members that raised an exception.
A click on a member in this list selects its row.

The details of a member contain:

- The signature and the class that declares it.
- The value with all digits, and a quantity also in the internal units of Revit.
- **Converter** for a number without a unit.
  It shows the number as a length, an area, a volume, and an angle.
- **Previous value** after an [edit](Member-values#edit-a-value).
- The fields for the [arguments of a method](Member-values#call-a-method-with-arguments) and the button **Evaluate**.
- **Performance** with the time and the memory of the call.

## Open a value

Some values are objects with their own members, for example the type of a wall.
To open such a value, click it, or select its row and press Enter.
The bar **Path** above the list then shows each step from the first object.

| Task                                    | Command                                                   |
|-----------------------------------------|-----------------------------------------------------------|
| Return to the previous object           | Press Backspace, or click a step in the bar **Path**.     |
| Open the value in a new window          | Click the value with Ctrl.                                |
| Open the selected object in a new window | Press Shift+Enter, or select **Open in New Window** in the menu. |

A new window shows the object next to the first window.
You can close each window separately.

## Go to the element in Revit

The menu of a row in the tree and in the list contains the commands of the object:

| Command                    | Shortcut | Effect                                                                                                            |
|----------------------------|----------|-------------------------------------------------------------------------------------------------------------------|
| **Select in Revit**        | F6       | Selects the elements in Revit.                                                                                    |
| **Show in Revit**          | F7       | Selects the elements and zooms a view to them.                                                                    |
| **Delete**                 | Delete   | [Deletes the elements](#delete-an-element) from the model.                                                        |
| **External Documentation** | F1       | Opens the page of the class or the member on [revitapidocs.com](https://www.revitapidocs.com) or Microsoft Learn. |

The commands **Select in Revit**, **Show in Revit**, and **Delete** also accept several objects.
In Revit 2023 and later, the first two work for a face, an edge, and other geometry with a reference.

In the list, F6, F7, and Delete use the element in the value of the selected row.
For example, F6 in the row `WallType` selects the wall type.
If the value isn't an element, they use the open object.

## Delete an element

1. Select one or several elements in the tree.
2. Press Delete, or select **Delete** in the menu.
3. Select **Delete** in the dialog.

Revit also deletes the elements that depend on them, for example the doors of a wall.
To return all deleted elements, select **Undo** in Revit.
If Revit rejects the deletion of one element, it deletes no element.
The message **Request failed** then shows the reason.

> [!IMPORTANT]
> In the list, Delete can delete another element than the open one.
> For example, it deletes the wall type in the row `WallType`.
> Check the name in the dialog.

The command isn't available for an element that Revit can't delete, for example an element of a linked model.

## See also

* [Member values](Member-values) — the edit of a value, the evaluation of a method, and the units.
* [Visualization](Visualization) — the geometry of an object in the views of Revit.
* [Keyboard shortcuts](Keyboard-shortcuts) — every shortcut of the window.
