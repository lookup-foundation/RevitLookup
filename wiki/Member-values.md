A member value is the result that Revit returns when RevitLookup reads a property or calls a method.
RevitLookup reads the values of an open object automatically.
A method that can change the model waits for your command.

## States of a value

Most rows show the value as text, for example `NonBearing` or `true`.
The following table lists the other states:

| Row shows                   | Meaning                                                                                                                      |
|-----------------------------|------------------------------------------------------------------------------------------------------------------------------|
| **Not evaluated**           | RevitLookup hasn't called the method. The call can change the model, take a long time, or require arguments. |
| **Disabled**                | RevitLookup never calls the member, because the call breaks the object or Revit. An example is `Dispose()`.                  |
| **No return value**         | The method ran and returned nothing.                                                                                         |
| `null`                      | The member returned no object.                                                                                               |
| `no element`                | The member returned the ID `-1`, `ElementId.InvalidElementId`.                                                               |
| `""`                        | The member returned an empty text.                                                                                           |
| `0 items`                   | The member returned an empty collection.                                                                                     |
| `3 variants`                | The method has an argument with a few possible values. RevitLookup called it with each of them.                              |
| The type of an exception    | The member raised an exception. The details contain its message.                                                             |
| **Unknown**                 | The add-in and the window have different versions. Update RevitLookup.                                                      |

For example, `CurtainGrid` of a basic wall is `null`.
`GetTopFaces()` of the same wall raises an exception.

## Evaluate a method

1. Select a row with the state **Not evaluated**, for example `Flip()`.
2. Press Alt+F8 to call the method in a transaction.
   For a method that doesn't change the model, press Enter.

> [!IMPORTANT]
> **Evaluate in a Transaction** commits the changes of the method to the document.
> Select **Undo** in Revit to revert them.

Revit rejects a change outside a transaction.
The row then shows an exception.
To call an evaluated member again, press F8.

## Refresh the values

The window doesn't repeat the calls when the model changes.
The button **The model changed** then appears in the status bar.
To read the values again, select this button or press F5.
A changed value has a badge with the previous one, for example `was 3000 mm`.

## Units

Revit stores lengths in feet and angles in radians.
A parameter has a unit in the Revit API.
RevitLookup converts its value to the unit of the project.
A property of a class, for example `Width`, returns a number without a unit.
RevitLookup shows this number unchanged.
**Converter** in the details shows it in other units: a `Width` of `0.385` is 117.5 mm.

To select metric or imperial units or to round the numbers, open [**Settings** > **General**](Settings#general).

## Copy a value

To copy the value of the selected rows, press Ctrl+C.
The copied number has all digits, also if the window rounds it.
The menu **Copy** of a row contains the other formats.
The following table shows them for the member `StructuralUsage` of the wall 875211:

| Command            | Copied text                                                     |
|--------------------|-----------------------------------------------------------------|
| **Member Name**    | `StructuralUsage`                                               |
| **Name and Value** | `StructuralUsage: NonBearing`                                   |
| **Path**           | `875211.StructuralUsage`                                        |
| **C# Expression**  | `((Wall)doc.GetElement(new ElementId(875211))).StructuralUsage` |
| **ID**             | `875211`                                                        |
| **Object Name**    | The name of the wall.                                           |
| **JSON**           | The selected rows as JSON.                                      |

The [search](Search-elements#open-a-value-by-its-path) and the [command line](Command-line#read-the-members-of-an-element) accept the copied path.

## See also

* [Member explorer](Member-explorer) — the window that shows the values.
* [Extensions](extensions) — the values that RevitLookup adds to the members of the API.
* [Profiler](Events-and-profiler#profiler) — the time and the memory of each call.
