The command `revitlookup` finds, reads, and changes the elements of the model that is open in Revit.
It works in PowerShell, in the command prompt, and in a script of another program.
Revit must be open.

The [installer](Versions#installation) adds the command to `PATH`.
If a terminal doesn't find it, open a new terminal.
**Settings** > **Command Line** in the window shows the state of the command and its full path.

## Commands

| Command                    | Action                                                         |
|----------------------------|----------------------------------------------------------------|
| `revitlookup session list` | List the open Revit sessions.                                  |
| `revitlookup find`         | Find elements in the open document.                            |
| `revitlookup get`          | Read the members of elements.                                  |
| `revitlookup set`          | Change the parameters of elements.                             |
| `revitlookup run`          | [Run a C# script](Scripts) in Revit.                           |
| `revitlookup mcp`          | Start the [MCP server](MCP-server) for an AI client.           |

To see the flags and the examples of a command, add `--help`, for example `revitlookup find --help`.

## Find elements

The following command finds walls that are longer than 5000 mm in a project with millimeters:

```console
> revitlookup find --category Walls --where "Length > 5000" --limit 5
ID      NAME                                    CLASS
875211  Interior - 118mm Partition              Wall
875225  Exterior - Ochre Stucco on CMU 427mm    Wall
875239  Exterior - Charcoal Brick on CMU 496mm  Wall
875246  Curtain Wall Storefront                 Wall
875253  Interior - Blockwork 140 Lined          Wall

Showing 5 of 322 elements. Set '--limit' to see more.
```

The conditions of the command are optional.
An element must meet all of them:

| Condition               | Finds                                                                                                |
|-------------------------|------------------------------------------------------------------------------------------------------|
| `<text>`                | The elements that contain the text in their name.                                                    |
| `--category <name>`     | The elements of a category.                                                                          |
| `--class <name>`        | The elements of a class of the Revit API and of the classes that derive from it.                     |
| `--level <name>`        | The elements on a level.                                                                             |
| `--where <condition>`   | The elements with a value of a parameter. The signs are `=`, `!=`, `>`, `>=`, `<`, and `<=`.         |

The numbers in `--where` have the units of the project.
To add a condition, repeat the flag.
By default, the command prints 30 elements.

## Read the members of an element

The command `get` prints the members of an element:

```powershell
revitlookup get 875267
```

A path after the ID selects one value:

```console
> revitlookup get 875267.WallType.Width
0.5419947506561679
```

A path can also contain a parameter by its name:

```powershell
revitlookup get "875267.Parameters['Mark']"
```

A member returns the value of the Revit API.
In the preceding example, the width is in feet.
A parameter has the units of the project.

## Print JSON

The flag `--json` prints the selected members of several elements:

```console
> revitlookup get 875267 875344 --json WallType.Name,Width
[
    { "$path": "875267", "WallType.Name": "Interior - 165mm Partition (2-hr)", "Width": 0.5419947506561679 },
    { "$path": "875344", "WallType.Name": "Interior - Blockwork 190 Plastered", "Width": 0.7086614173228346 }
]
```

The command `find` accepts the same flag.
Without a value, `--json` prints the names of the available members.
In PowerShell, `ConvertFrom-Json` creates objects from the output:

```powershell
(revitlookup find --category Walls --json Name,Width | ConvertFrom-Json) | Sort-Object Width
```

## Change parameters

The command `set` writes parameters of one or several elements:

```console
> revitlookup set 875267 875344 --parameter Mark=W-12 --parameter Comments=Checked
ID      PARAMETER  VALUE
875267  Mark       W-12
875267  Comments   Checked
875344  Mark       W-12
875344  Comments   Checked

Warning: Elements have duplicate "Mark" values.
```

All changes are in one transaction.
If Revit rejects one value, the model doesn't change.
To clear a parameter, write no value after the equals sign: `--parameter Comments=`.
To revert the command, select **Undo** in Revit.

## Select a Revit session and a document

If one Revit is open, the commands use it.
If several are open, select one by its version or its ID:

```powershell
revitlookup find Brick --session 2027
```

The command `session list` prints the IDs and the open documents:

```console
> revitlookup session list
ID     REVIT  DOCUMENTS
18244  2027   Snowdon Towers Sample Architectural.rvt
```

By default, a command uses the active document.
To use another open document, add `--document` with its title.

## Exit codes

| Code | Meaning                                                                         |
|------|---------------------------------------------------------------------------------|
| 0    | The command completed. A search without results also returns 0.                 |
| 1    | The command failed, for example because the element doesn't exist.              |
| 2    | The command line is wrong. The message names the wrong argument.                |

The command writes results to the standard output.
It writes errors and warnings to the standard error output.

## See also

* [Scripts](Scripts) — the Revit API in a C# file.
* [MCP server](MCP-server) — the same commands for an AI client.
* [Search elements](Search-elements#open-a-value-by-its-path) — the same paths in the window.
* [Troubleshooting](Troubleshooting#the-command-line) — the messages of the commands.
