The panel at the bottom of the window has two tabs.
**Events** records the events that Revit raises.
**Profiler** shows the time and the memory that each member of the open object used.
To open or close a tab, select its button in the status bar.

## Events

An event of the Revit API informs an add-in about an action, for example `DocumentChanged` after a transaction.
The following picture shows the events of a canceled save, a failed export, and an add-in that renumbers doors:

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/events-dark.png">
    <img alt="The tab Events with six events, their arguments, and their callers" src="images/events-light.png">
</picture>

### Record events

By default, the recording is off.

1. Select **Events** in the status bar.
2. Select **Record**.
3. Change the model in Revit, for example move a wall.

The latest event appears at the top.
The recording continues when you open another section of the window.
To stop it, select **Record** again.

Each row has four columns:

| Column        | Contents                                                                                       |
|---------------|------------------------------------------------------------------------------------------------|
| **Time**      | The time of the event with milliseconds.                                                       |
| **Event**     | The name of the event. A color marks a canceled or a failed action.                            |
| **Arguments** | A short text from the arguments, for example `Renumber doors: 28 modified`.                    |
| **Caller**    | The method of the add-in that caused the event, or `Revit`.                                    |

The right half of the tab shows the arguments of the selected event.
To open the arguments as an object, press Enter or select **Open Arguments** in the menu of the row.

Equal events in a row without arguments have one row with a count, for example `×12`.
The table contains the last 10,000 rows.
All windows show the same events.

### Select the recorded events

**Filter** contains the list of all events.
By default, it excludes `UIApplication.Idling` and `Application.ProgressChanged`, because Revit raises them continuously.

- To record every event, select **All**.
- To record one event, select **None** and then the event.
- To return to the initial selection, select **Default**.

RevitLookup saves the selection for the next start.

## Profiler

The profiler shows which members slow down the reading of an object.
The slowest member is at the top:

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/profiler-dark.png">
    <img alt="The tab Profiler with the members of a wall, their share of the total time, their time, and their allocated size" src="images/profiler-light.png">
</picture>

The columns contain the following values:

| Column              | Contents                                                                    |
|---------------------|-----------------------------------------------------------------------------|
| **% of total time** | The share of the member in the time of all evaluated members of the object. |
| **Time**            | The time of the call inside Revit.                                          |
| **Allocated size**  | The memory that the call allocated.                                         |

A click on a row selects the member in the list.

Revit 2021–2024 runs on .NET Framework and doesn't report the allocated size.
The profiler shows one object.
It is empty for a set of objects.

## See also

* [Member values](Member-values#evaluate-a-method) — the members that RevitLookup calls only on your command.
* [Member explorer](Member-explorer) — the details with the time of one member.
