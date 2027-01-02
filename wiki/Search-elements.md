The search above the tree finds elements in all open documents by their name, ID, UniqueId, or IFC GUID.
It also opens a value by its path.
The search in the list is separate: it finds [members](Member-explorer#read-the-members) of the open object.

The following picture shows the elements with `brick` in their name:

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/search-dark.png">
    <img alt="The search field with the text brick and the found materials and walls" src="images/search-light.png">
</picture>

## Find elements

1. Press Ctrl+K.
2. Enter the text, for example `brick`.
3. Press the Down key to move to the results and select an element.

If the search finds one element, Enter opens it.
To close the search and return to the tree, press Esc.
The tree shows the same rows as before the search.
If you opened a result, the tree shows the row of this element.

The search ignores the case of the letters.
A name matches if it contains the text.
The results also contain categories and the branch **Element types**.
If several documents are open, each document with results has a separate row.

## Find several elements

A list of values finds all of them, for example the IDs from a warning of Revit:

```text
875211, 875225, 875239
```

The following characters separate the values:

| Separator                        | Example                       |
|----------------------------------|-------------------------------|
| Comma                            | `875211, 875225`              |
| Semicolon                        | `Partition; Storefront`       |
| Tab or line break                | A column of a spreadsheet     |
| Space, only between IDs          | `875211 875225`               |

A space inside a name is a part of the name.
For example, `Curtain Wall` is one value.

You can paste a column from a spreadsheet.
The field shows its lines with commas between them.

## Search by an identifier

The search accepts the following identifiers of an element:

| Identifier | Example                                         |
|------------|-------------------------------------------------|
| ID         | `875211`                                        |
| UniqueId   | `17836a3c-e764-47fa-a2e0-08216444f621-0007882c` |
| IFC GUID   | A text of 22 characters                         |

One number also finds the elements that contain it in their name.
In a list of values, a number is only an ID.

## Open a value by its path

A path names an object and the members after it.
For example, `875211.WallType` is the type of the wall 875211.
To copy the path of a row, select **Copy** > **Path** in its menu.

To open a path, paste it into the search and press Enter.
A path begins with an element ID or with one of the following names:

| Start                                                 | Object                                                         |
|-------------------------------------------------------|----------------------------------------------------------------|
| `Document`                                            | The active document                                            |
| `Application`, `UIApplication`, `UIControlledApplication` | An object of the application                               |
| `Ribbon`, `Commands`, `PerformanceAdviser`, `Rules`, `Updaters`, `Schemas`, `Services` | A branch of the section [**Revit**](Revit-session) |
| `Revit` | The first row of the section **Revit** |

The [command line](Command-line#read-the-members-of-an-element) and the [MCP server](MCP-server) use the same paths.

## See also

* [Compare objects](Compare-objects) — how to compare the found elements.
* [Reference](Reference) — the search for a parameter or a category of the Revit API.
* [Keyboard shortcuts](Keyboard-shortcuts) — the keys of the tree.
