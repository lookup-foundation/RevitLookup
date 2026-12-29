A member value is the result that Revit returns when RevitLookup reads a property or calls a method.
RevitLookup reads the values of an open object automatically.
A method that can change the model waits for your command.
You can also change the value of a parameter or a property.

## States of a value

Most rows show the value as text, for example `NonBearing` or `true`.
The following table lists the other states:

| Row shows                | Meaning                                                                                                           |
|--------------------------|-------------------------------------------------------------------------------------------------------------------|
| **Not evaluated**        | RevitLookup hasn't called the method. The call can change the model, take a long time, or require arguments.      |
| **Transaction required** | Revit rejected the call because the method changes the model. [Evaluate it in a transaction](#evaluate-a-method). |
| **Disabled**             | RevitLookup never calls the member, because the call breaks the object or Revit. An example is `Dispose()`.       |
| **No return value**      | The method ran and returned nothing.                                                                              |
| `null`                   | The member returned no object.                                                                                    |
| `no element`             | The member returned the ID `-1`, `ElementId.InvalidElementId`.                                                    |
| `""`                     | The member returned an empty text.                                                                                |
| `0 items`                | The member returned an empty collection.                                                                          |
| `3 variants`             | The method has an argument with a few possible values. RevitLookup called it with each of them.                   |
| The type of an exception | The member raised an exception. The details contain its message.                                                  |
| **Unknown**              | The add-in and the window have different versions. Update RevitLookup.                                            |

For example, `CurtainGrid` of a basic wall is `null`.
`GetTopFaces()` of the same wall raises an exception.

## Edit a value

The following steps change the base offset of a wall:

1. Open the wall and click the value of `Parameters` in the list of the members.
2. Select the row **Base Offset** and press F2.
3. Enter the offset, for example `-100`.
4. Press Enter.

The following picture shows the field before the last step:

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/edit-value-dark.png">
    <img alt="The parameters of a wall: the field with the text -100 in the row Base Offset and the previous value of Top Offset in a badge" src="images/edit-value-light.png">
</picture>

RevitLookup writes the value in a transaction.
The row then has a badge with the previous value, for example `was -250 mm`.
To write the previous value again, select **Restore Value** in the menu of the row.
You can also select **Undo** in Revit.

The following actions also start or end the edit:

| Action                                           | Effect                             |
|--------------------------------------------------|------------------------------------|
| Select the pencil **Edit** at the end of the row | Opens the field.                   |
| Double-click a value that isn't a link           | Opens the field.                   |
| Click outside the field                          | Writes the value, as Enter does.   |
| Press Esc                                        | Closes the field without a change. |

If Revit rejects the value, the field shows the reason, for example `"high" is not a valid value of "Base Offset".`
The model doesn't change.

To change several objects at once, [compare them](Compare-objects#edit-a-value-of-several-objects).

### Texts that the field accepts

The text depends on the type of the value:

| Value                                      | Text                                                            |
|--------------------------------------------|-----------------------------------------------------------------|
| A text                                     | `Checked`                                                       |
| A parameter with a unit                    | `2750`, `3000 mm`, or `10'`                                     |
| A number of a property                     | `9.02`, with a decimal point and in the internal units of Revit |
| Yes or no, or an enumeration               | A name from the list of the field                               |
| An element, for example the type of a wall | The ID of the element, for example `8300`                       |
| A vector                                   | `0, 0, 1`                                                       |

If you enter a parameter without its unit, the number has the unit of the row.
For example, `10` is `10'` if you selected **Imperial** in [**Settings** > **General**](Settings#general).

### Values that you can't edit

The row of the following values has no pencil:

- A read-only parameter or property, for example the parameter **Area** of a wall.
- An object that no text describes, for example a `BoundingBoxXYZ`.
- The result of a method or an extension.

To change such an object, call one of its methods or run a [script](Scripts).

## Evaluate a method

1. Select a row with the state **Not evaluated**, for example `Flip()`.
2. Press Enter to call the method.
3. If the row shows **Transaction required**, press Alt+F8 to call the method in a transaction.

The details contain the same commands: the check box **Run in a transaction** and the button **Evaluate**.
To call an evaluated member again, press F8.

> [!IMPORTANT]
> A call in a transaction commits the changes of the method to the document.
> Select **Undo** in Revit to revert them.

## Call a method with arguments

By default, the list hides the methods with arguments.
To show them, select **Filter and sort** and then **Methods with parameters**.

The following steps find the parameter **Comments** of a wall:

1. Select the row `LookupParameter(string)` and press Enter.
   The details show a field for each argument.
2. Enter `Comments` in the field **name**.
3. Press Enter or select **Evaluate**.

The following picture shows the method after the call:

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/method-arguments-dark.png">
    <img alt="The method LookupParameter with the argument Comments in the details and the found parameter in its row" src="images/method-arguments-light.png">
</picture>

The row shows the returned parameter.
To open it, click the value.
If the method changes the model, select **Run in a transaction** before the call.

The gray text of an empty field is the type of the argument.
The following table shows the text for each type:

| Type of the argument    | Text                                                                         |
|-------------------------|------------------------------------------------------------------------------|
| `string`                | `Comments`                                                                   |
| `int`, `double`         | `1` or `3.28`, with a decimal point                                          |
| `bool`, an enumeration  | A name from the list of the field                                            |
| `ElementId`, an element | The ID, for example `875211`                                                 |
| `XYZ`, `UV`             | `0, 0, 1` or `0.5, 0.5`                                                      |
| `Guid`                  | `d2f1a3b4-5c6d-4e7f-8a9b-0c1d2e3f4a5b`                                       |
| `ForgeTypeId`           | The identifier, for example `autodesk.unit.unit:millimeters-1.0.1`           |
| `Document`              | The title of an open document. An empty field is the document of the object. |

The field of an optional argument contains the default value.
If a text has another form, the message under the field shows an example.

The fields don't accept other types, for example a `Curve` or a collection.
Use a [script](Scripts) for such a method.
A set of objects shows no methods with arguments.
Open one object to call them.

## Refresh the values

The window doesn't repeat the calls when the model changes.
The button **The model changed** then appears in the status bar.
It also appears after you edit a value, because the change can affect other members.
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
* [Command line](Command-line#change-parameters) — the change of parameters from a terminal.
* [Extensions](extensions) — the values that RevitLookup adds to the members of the API.
* [Profiler](Events-and-profiler#profiler) — the time and the memory of each call.
