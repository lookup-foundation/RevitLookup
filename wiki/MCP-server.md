RevitLookup contains a server of the [Model Context Protocol](https://modelcontextprotocol.io) (MCP).
An AI client uses it to find, read, and change the elements of the open model.
For example, you can ask the client which walls have no mark.

## Add the server to a client

1. Open **Settings** > **MCP Server** in the window.
2. Select **Auto-Configure** next to your client.
3. Restart the client.

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/settings-mcp-dark.png">
    <img alt="The page MCP Server with the AI clients and the exposed tools" src="images/settings-mcp-light.png">
</picture>

The page shows the clients that it finds on the computer:

| Client             | Settings file                                        |
|--------------------|------------------------------------------------------|
| Claude Code        | `%UserProfile%\.claude.json`                         |
| Claude Desktop     | `%AppData%\Claude\claude_desktop_config.json`        |
| Codex              | `%UserProfile%\.codex\config.toml`                   |
| Cursor             | `%UserProfile%\.cursor\mcp.json`                     |
| Junie              | `%UserProfile%\.junie\mcp\mcp.json`                  |
| Visual Studio Code | `%UserProfile%\.copilot\mcp-config.json`             |

RevitLookup adds the entry `revitlookup` and doesn't change the other entries of the file.
To delete the entry, open the menu of the client and select **Remove Configuration**.

For another client, select **Copy Configuration** under **Manual Configuration** and paste the text into its settings.

## Tools

| Tool       | Action                                                                 | Changes the model |
|------------|------------------------------------------------------------------------|-------------------|
| `sessions` | Lists the running Revit sessions and their open documents.             | No                |
| `find`     | Finds elements by a category, a class, or the value of a parameter.    | No                |
| `get`      | Reads elements, their parameters, and the members of the Revit API.    | No                |
| `set`      | Changes parameters of elements in one transaction.                     | Yes               |
| `run`      | Runs a [C# script](Scripts) inside Revit 2025 or later.                | Yes               |

The tools `find`, `get`, `set`, and `run` do the same as the [commands](Command-line) with these names.
Your client can ask for your permission before each call.
The tool `run` undoes the changes of a script if the client doesn't request to commit them.

## Example

Open a project in Revit and ask the client:

```text
Find the interior walls that are thinner than 120 mm and write "Check" to their comments.
```

The client calls `find` and `get` to select the walls.
It then calls `set` to write the parameter **Comments**.
To revert the change, select **Undo** in Revit.

## Several versions of Revit

**Auto-Configure** adds the server of one version of Revit: the version whose window you use.
The server connects only to this version.
To use another version, open its window and select **Auto-Configure** there.
The new path replaces the previous one.

A client can also start the command `revitlookup`:

```json
{
    "mcpServers": {
        "revitlookup": {
            "command": "revitlookup",
            "args": ["mcp"]
        }
    }
}
```

In the preceding configuration, the command selects the version of the open Revit when the client starts the server.
If several versions are open, it selects the latest one.
The page **MCP Server** shows the state **Configured** for this entry.
It shows the same state for an entry with the full path of `revitlookup.exe`.

## See also

* [Command line](Command-line) — the same functions in a terminal.
* [Troubleshooting](Troubleshooting#the-ai-client-doesnt-show-the-tools) — a client without the tools.
