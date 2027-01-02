The comparison shows several objects in one list, table, or set of charts.
It starts when you open more than one object.
For example, select 412 walls to see their types, their widths, and the walls without a mark.

## Open several objects

Each of the following actions opens a set of objects:

- Click a group in the tree, for example the category **Walls**.
- Click several rows of the tree with Ctrl.
- Select several elements in Revit.
- Click a value with a share, for example `false (355)`.

The window reads up to 5,000 objects.
For a larger set, the status bar shows the number of read objects and the button **Read All**.

## List

The layout **List** shows one row for each member:

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/compare-list-dark.png">
    <img alt="The members of 412 walls: a common value, a bar with the shares of the values, or a range of numbers" src="images/compare-list-light.png">
</picture>

The value of a row depends on the values of the objects:

| Row shows                                       | Meaning                                                                   |
|-------------------------------------------------|---------------------------------------------------------------------------|
| One value, for example `no element`             | All objects have this value.                                              |
| A bar and values, for example `false (355)`     | 355 objects have the value `false`. The bar shows the share of each value. |
| A range and a count, for example `82 values`    | The numbers are different. The range contains the smallest and the largest one. |

To open only the objects with one value, click this value.
To open them in a new window, click the value with Ctrl.

To hide the members with a common value, select **Filter and sort** and set **Values** to **Different**.

## Table

The layout **Table** shows one row for each object and one column for each member:

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/compare-table-dark.png">
    <img alt="A table of walls with a column for each member and a chart in the header of each column" src="images/compare-table-light.png">
</picture>

The table shows only the members with different values.
You can change its columns:

- To sort the objects, click the header of a column.
- To move a column, drag its header.
- To pin or hide a column, open the menu of its header and select **Pin** or **Hide Column**.
- To select the columns in a list, open **Filter and sort** and use **Columns**.

The menu of a row has the command **Keep Only This Value**.
It opens the objects that have the same value in the selected column.
To compare only a part of the objects, select their rows and then **Compare N Objects** in the menu.

To copy the rows to a spreadsheet, select them and press Ctrl+C.
The copied text contains a tab between the columns.

## Charts

The layout **Charts** shows how the values divide the objects:

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/compare-charts-dark.png">
    <img alt="Charts of 412 walls: their types, widths, heights, and areas" src="images/compare-charts-light.png">
</picture>

- **Contents** shows the groups of the tree inside the set, for example the types of the walls.
- A number has a histogram with **Average** and **Sum**.
- A member with a few values has one bar for each value.
- **Empty parameters** shows the parameters without a value that you can change in Revit.
  For example, it shows how many walls have no **Mark**.

A click on a bar opens its objects.
A click on the title of a chart selects the member.

By default, the length of a bar is the number of objects.
To show the sum of a quantity, select it in **Bars show**.
For example, select the area to see which wall types cover the largest surface.

A member without a chart has the same value in all objects or a separate value in most of them.
The line **Same groups** below a chart lists the other members that divide the objects in the same way.

## Edit a value of several objects

The number of changed objects depends on the layout:

| Layout    | Changed objects                                              |
|-----------|--------------------------------------------------------------|
| **List**  | All open objects, also the ones that the window hasn't read. |
| **Table** | The objects in the selected rows.                            |

The following steps write the same mark to ten doors:

1. Click ten doors in the tree with Ctrl.
2. Select the layout **List** and the row **Mark**.
3. Press F2.
   If the doors have different marks, the field is empty and shows `10 unique values`.
4. Enter the mark and press Enter.

All changes are in one transaction.
If Revit rejects one value, no object changes.
To write the previous value of each object again, select **Restore Value** in the menu.

The objects must belong to the same document.
The page [Member values](Member-values#edit-a-value) describes the texts that the field accepts.

## Delete several elements

1. Select the rows in the table.
2. Press Delete, or select **Delete** in the menu.
3. Check the number of the elements in the dialog and select **Delete**.

> [!IMPORTANT]
> In the layout **List**, Delete deletes all open elements if the value of the selected row isn't an element.

If a command of Revit deletes an element of the set, its row in the table shows **Deleted**.
After an undo in Revit, the row shows the element again.
In a set with more than 100 objects, press F5 to see these changes.

## See also

* [Member explorer](Member-explorer) — the tree and the commands for one object.
* [Command line](Command-line#find-elements) — a condition that finds elements by the value of a parameter.
