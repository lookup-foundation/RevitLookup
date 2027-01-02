The section **Revit.ini** shows and changes the configuration file of Revit.
It lists the entries of your file together with the entries and the values of a new installation.
To open the section, press Ctrl+5.

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/revit-ini-dark.png">
    <img alt="The entries of Revit.ini with one changed value and the message about the restart of Revit" src="images/revit-ini-light.png">
</picture>

The tool bar shows the path of the file.
Revit reads the file when it starts.

## Change an entry

1. Find the entry with the search or with the list **All sections**.
2. Select the row and press F2.
3. Enter the value and press Enter.
4. Restart Revit.

A changed row has a badge with the previous value, for example `was 2171169`.
The bar above the table shows the number of changes.
Its button **Undo** reverts all changes that you made in the window.

> [!NOTE]
> Before the first change, RevitLookup copies the file to `Revit_RevitLookupBackup_<date and time>.ini` in the same folder.

## Enable and disable an entry

Revit reads only the entries with a mark in the column **Enabled**.
The other rows come from the file of a new installation or are disabled in your file.
When you change the value of such an entry, RevitLookup enables it.

The buttons above the table limit the rows:

| Button       | Shows                                                         |
|--------------|---------------------------------------------------------------|
| **All**      | All entries.                                                  |
| **Enabled**  | The entries that Revit reads from your file.                  |
| **Modified** | The entries with a value that differs from a new installation. |

## Add and delete an entry

To add an entry, select **New Entry** and enter the section, the name, and the value.

The buttons at the end of a row and its menu change the entry:

| Command               | Effect                                                             |
|-----------------------|--------------------------------------------------------------------|
| **Revert to Default** | Writes the value of a new installation.                            |
| **Delete**            | Removes the entry from your file.                                  |
| **Edit…**             | Changes the section, the name, and the value.                      |
| **Copy Line**         | Copies the entry in the format of the file, for example `ViewCubeSize=2`. |

## Open the file and its documentation

The menu **More** at the end of the tool bar contains:

- **Open File** — opens the file in the default editor of Windows.
- **Copy Path** — copies the path of the file.
- **Description of the Entries** — opens the documentation of Autodesk.

If another program changes the file, the section shows the change when you return to the window.

## See also

* [Troubleshooting](Troubleshooting#reading-revitini-failed) — what to do if the section doesn't open.
* [Revit.ini in the documentation of Autodesk](https://help.autodesk.com/view/RVT/2027/ENU/?guid=GUID-9ECD669E-81D3-43E5-9970-9FA1C38E8507) — the meaning of each entry.
