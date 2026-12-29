The section **Reference** lists the identifiers of the Revit API with their labels in the language of Revit.
It contains the enumerations `BuiltInParameter` and `BuiltInCategory` and the classes with a `ForgeTypeId`, for example `SpecTypeId` and `UnitTypeId`.
To open the section, press Ctrl+3.

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/reference-dark.png">
    <img alt="The categories of the Revit API and the details of the category Walls" src="images/reference-light.png">
</picture>

## Find an identifier

You know the label of a parameter in Revit and need its name in the code:

1. Press Ctrl+F.
2. Enter the label, for example `Unconnected Height`.
3. Select the row and read **Code** in the details, for example `BuiltInParameter.WALL_USER_HEIGHT_PARAM`.

The search compares the text with the name, the label, and the value.
It also accepts a class and a name, for example `BuiltInCategory.OST_Walls`.
To see the identifiers of one class, select it in the tree.

## Copy an identifier

The menu of a row contains the following commands:

| Command                | Example                       |
|------------------------|-------------------------------|
| **Copy Name** (Ctrl+C) | `OST_Walls`                   |
| **Copy Label**         | `Walls`                       |
| **Copy Value**         | `-2000011`                    |
| **Copy C# Expression** | `BuiltInCategory.OST_Walls`   |

## Go from an identifier to the model

The details of an identifier have the following buttons:

- **Open Members** opens the object of the identifier, for example the `Category` of `OST_Walls`.
  A double click on the row has the same effect.
- **Show 412 Elements in the Model** opens the elements with this category or parameter in the section **Model**.
  The number is the count of the elements in the active document.

Both buttons require an open document.

## See also

* [Compare objects](Compare-objects) — the view of several elements of one category.
* [Search elements](Search-elements) — the search in the model.
* [Command line](Command-line#find-elements) — the search by a category and a parameter in a terminal.
