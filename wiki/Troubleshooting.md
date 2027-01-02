A message of RevitLookup names the problem and the action that solves it.
The following sections describe the most frequent messages.
If your problem isn't here, [report it](#report-a-problem).

## The window

### Waiting for Revit

The message **Revit responds after the active tool or dialog closes.** appears while Revit is busy.
Revit reads and changes the model only between its own commands.
After one second, the message also contains the waiting time, for example `Waiting time: 5 seconds.`

Close the dialog or finish the active command in Revit.
The window then continues.
To cancel the reading, press Esc.

### The window of RevitLookup failed

Revit shows this dialog if the process of the window ends unexpectedly.
Select **Open RevitLookup** to start the window again.
The dialog contains the path of the journal of Revit with the details.

### Restart Revit to finish the update

The add-in and the window have different versions.
Close each open Revit of this version and start Revit again.

### F12 doesn't open RevitLookup

Another command of Revit or of an add-in has the shortcut F12.
Assign another shortcut to **Inspect Selection** in the dialog **Keyboard Shortcuts** of Revit.

### The object is deleted

The open object doesn't exist in the model.
To return it, undo the deletion in Revit: the window then shows the object again.
You can also select another object.
The same message for several objects is **The objects are deleted**.

### The document is closed

Revit closed the document of the open object.
Open the document in Revit and select the object again.

### The reading was canceled

You pressed Esc or selected **Cancel** during the reading.
Select **Try Again**.

### The reading of the object failed

Revit raised an exception in place of the members.
The text below the message contains the type of the exception and its message.
Select **Try Again**.
If the message appears again, [report the problem](#report-a-problem) with this text.

### No members found

The search or the selected kind of members hides all rows.
Select **Show All** to clear the search and to show **All members**.

If a member is still missing, open **Filter and sort**.
By default, the panel **Filter** hides several members, for example the [non-public ones](Member-explorer#read-the-members).

### Transaction required

The method changes the model.
Revit rejects a change outside a transaction.
Select **Evaluate in a Transaction** in the menu, or press Alt+F8.

### Request failed

Revit rejected a command, for example the deletion of an element.
The text below the message contains the reason.
The model doesn't change.

### A value has no pencil

The parameter or the property is read-only, or its value has no text.
The page [Member values](Member-values#values-that-you-cant-edit) lists these values.

### Drawing failed

Revit draws a shape only in the open views of the document.
Open a view of the document and select **Show in Revit** again.

### Reading Revit.ini failed

The text below the message states the reason:

- If another program blocks the file, close the program and select **Try Again**.
- If the file is missing, restart Revit. Revit creates the file.
- If the file is damaged, restore it from its copy `Revit_RevitLookupBackup_<date and time>.ini` in the same folder.

## The update

### Failed to check for updates

| Message                                                                         | Action                                                       |
|---------------------------------------------------------------------------------|--------------------------------------------------------------|
| **The connection to GitHub failed. Check your network and try again.**          | Check that the proxy or the firewall permits `github.com`.   |
| **GitHub received too many requests from your network. Try again in an hour.**  | Wait an hour.                                                |

### Failed to install version X

| Message                                                                                       | Action                                                        |
|-----------------------------------------------------------------------------------------------|---------------------------------------------------------------|
| **The installation requires administrator rights. Try again and confirm them.**               | Select **Try Again** and confirm the request of Windows.      |
| **Another publisher signed the file. Download it again.**                                     | Select **Try Again**. RevitLookup installs only a file with its own signature. |
| **The installation failed three times. Download the file and install it yourself.**           | Select **Download in Browser**, close Revit, and run the file. |

### Revit is using RevitLookup

The installer shows this message if Revit of the same version is open.
Close this Revit and start the installer again.

## The command line

### The terminal doesn't find revitlookup

- Open a new terminal: a terminal reads `PATH` only at its start.
- Run the installer again and select the component **Command line and MCP server**.
- After an installation from the bundle, use the full path from **Settings** > **Command Line**.

### Revit is closed

The commands work only with an open Revit.
Start Revit and repeat the command.

### Several Revit sessions are open

Select one session by its version, for example `--session 2027`.
If two Revit of one version are open, use the ID from `revitlookup session list`.

### Revit took more than 10 seconds to respond

A dialog or a command is active in Revit.
Close it and repeat the command.

### A script requires the .NET SDK

[Install the SDK](Scripts#prerequisites) and open a new terminal.

## The AI client doesn't show the tools

1. Restart the client: it reads its settings at the start.
2. Open Revit and wait until its start page appears.
3. Open **Settings** > **MCP Server** in the window.
4. If the client has the message **Configured, but the path of the server changed. Configure it again.**, select **Auto-Configure**.

## Find the logs

RevitLookup writes two logs:

| Log                 | Place                                                 | Contains                                     |
|---------------------|-------------------------------------------------------|----------------------------------------------|
| Log of the window   | `%LocalAppData%\LookupFoundation\RevitLookup\Logs`    | The messages and the errors of the window.   |
| Journal of Revit    | `%LocalAppData%\Autodesk\Revit\Autodesk Revit 2027\Journals` | The errors of the add-in.                    |

RevitLookup deletes a log of the window after seven days.

## Report a problem

1. Open **About** in the window.
2. Select **Copy** in the menu of the list with the version.
3. Select **Report a Problem** and paste the text into the issue.
4. Attach the log if the window failed.

Remove the names of your projects from the log before you publish it.

## See also

* [Versions](Versions) — the installation and the update.
* [Issues](https://github.com/lookup-foundation/RevitLookup/issues) — the known problems.
