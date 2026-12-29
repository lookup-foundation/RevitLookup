A message of RevitLookup names the problem and the action that solves it.
The following sections describe the most frequent messages.
If your problem isn't here, [report it](#report-a-problem).

## The window

### Waiting for Revit

The message **Revit responds after the active tool or dialog closes.** appears while Revit can't read the model.
Revit reads it only between its own commands.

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
Undo the deletion in Revit, or select another object.

### No members found

The search or the panel **Filter** hides all members.
Select **Show All**.
Some members are hidden by default, for example the [non-public ones](Member-explorer#read-the-members).

### A method shows an exception about a transaction

The method changes the model.
Select **Evaluate in a Transaction** in the menu, or press Alt+F8.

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
