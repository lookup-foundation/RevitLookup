A script is one C# file that RevitLookup compiles and runs inside the open Revit.
It uses the whole Revit API and requires no add-in project.
Use a script for a task that the [commands](Command-line) `find`, `get`, and `set` don't cover.

## Prerequisites

- Revit 2025 or later.
- The .NET SDK 10 or later:

  ```powershell
  winget install Microsoft.DotNet.SDK.10
  ```

## Run a script

1. Save the following code as `check-walls.cs`:

   ```csharp
   #:package Nice3point.Revit.Toolkit

   using Autodesk.Revit.DB;
   using Nice3point.Revit.Toolkit;

   var document = RevitContext.ActiveDocument!;
   var walls = new FilteredElementCollector(document).OfClass(typeof(Wall)).ToArray();
   walls.Dump("Name", "WallType.Width");

   using var transaction = new Transaction(document, "Check the walls");
   transaction.Start();

   foreach (var wall in walls)
   {
       wall.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).Set(args[0]);
   }

   transaction.Commit();
   ```

2. Open a project with walls in Revit.
3. Run the script with one argument:

   ```powershell
   revitlookup run check-walls.cs -- Checked
   ```

In the preceding script:

- `#:package` adds a NuGet package. The packages `Nice3point.Revit.*` receive the version of the open Revit.
- `RevitContext.ActiveDocument` returns the active document.
- `Dump` prints the selected members of the first 30 walls as JSON.
- `args` contains the arguments after `--`.

The file is a [file-based program](https://learn.microsoft.com/dotnet/core/sdk/file-based-apps) of .NET.
RevitLookup adds the assemblies of the Revit API to it.

## Commit the changes

By default, RevitLookup undoes the changes of a script after its end.
You can check the output before you change the model.
To commit the changes, add `--commit` before the arguments of the script:

```powershell
revitlookup run check-walls.cs --commit -- Checked
```

RevitLookup also undoes the changes of a script that fails or that you cancel.

> [!WARNING]
> A script has the same access to the computer as an add-in.
> Run only the scripts that you trust.

## Print an object

| Call                                   | Prints                                             |
|----------------------------------------|----------------------------------------------------|
| `wall.Dump()`                          | The first 30 members of the object.                |
| `walls.Dump("Name", "WallType.Width")` | The selected members of the first 30 objects.      |
| `Console.WriteLine("Done")`            | A text.                                            |

## Limitations

- Revit doesn't react to its user during a script.
  Divide a long task into several runs.
- A script must start its own transaction before a change.

## See also

* [Command line](Command-line) — the other commands and the selection of a Revit session.
* [MCP server](MCP-server) — the tool `run` for an AI client.
* [Nice3point.Revit.Toolkit](https://github.com/Nice3point/RevitToolkit) — the package with `RevitContext`.
