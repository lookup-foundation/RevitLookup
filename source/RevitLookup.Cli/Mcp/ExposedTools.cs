// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using RevitLookup.Contracts.Mcp;

namespace RevitLookup.Cli.Mcp;

/// <summary>
///     Represents the tools of the server without the ones that the user turned off in the window.
/// </summary>
/// <remarks>A change of the settings changes the <see cref="Collection" /> of a running server. The server then notifies its client.</remarks>
internal sealed class ExposedTools : IDisposable
{
    private readonly Lock _lock = new();
    private readonly string _settingsPath;
    private readonly IReadOnlyList<ModelTool> _tools;
    private readonly FileSystemWatcher? _watcher;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ExposedTools" /> class.
    /// </summary>
    /// <param name="tools">All tools of the server.</param>
    /// <param name="settingsFolder">The folder of the settings for all versions of Revit.</param>
    public ExposedTools(IReadOnlyList<ModelTool> tools, string settingsFolder)
    {
        _tools = tools;
        _settingsPath = Path.Combine(settingsFolder, McpServerSettings.FileName);
        _watcher = Watch(settingsFolder);
        Refresh();
    }

    /// <summary>
    ///     Gets the tools that the client can use.
    /// </summary>
    public McpServerPrimitiveCollection<McpServerTool> Collection { get; } = [];

    /// <summary>
    ///     Adds the rejection of a disabled tool to the calls of the client.
    /// </summary>
    /// <param name="next">The handler that calls the tool.</param>
    /// <returns>The handler that reads the settings before each call.</returns>
    /// <remarks>A client that ignores the notification calls a tool of its previous list.</remarks>
    public McpRequestHandler<CallToolRequestParams, CallToolResult> RejectDisabled(McpRequestHandler<CallToolRequestParams, CallToolResult> next)
    {
        return async (request, cancellationToken) =>
        {
            Refresh();
            var name = request.Params.Name;
            if (Collection.TryGetPrimitive(name, out _) || !_tools.Any(tool => tool.ProtocolTool.Name == name))
            {
                return await next(request, cancellationToken);
            }

            return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = $"The tool '{name}' is off. Turn it on in RevitLookup: Settings > MCP Server > Exposed Tools." }] };
        };
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _watcher?.Dispose();
    }

    private FileSystemWatcher? Watch(string folder)
    {
        try
        {
            // Windows reports the changes of an existing folder
            Directory.CreateDirectory(folder);

            // The window writes a temporary file and gives it the name of the settings
            var watcher = new FileSystemWatcher(folder, McpServerSettings.FileName);
            watcher.Created += OnWatcherFileChanged;
            watcher.Changed += OnWatcherFileChanged;
            watcher.Renamed += OnWatcherFileChanged;
            watcher.Deleted += OnWatcherFileChanged;
            watcher.EnableRaisingEvents = true;

            return watcher;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Each call also reads the settings
            return null;
        }
    }

    private void OnWatcherFileChanged(object sender, FileSystemEventArgs eventArgs)
    {
        Refresh();
    }

    private void Refresh()
    {
        lock (_lock)
        {
            var disabledTools = McpServerSettings.Read(_settingsPath).DisabledTools;

            using (Collection.DeferChangedEvents())
            {
                foreach (var tool in _tools)
                {
                    if (disabledTools.Contains(tool.ProtocolTool.Name))
                    {
                        Collection.Remove(tool);
                    }
                    else
                    {
                        Collection.TryAdd(tool);
                    }
                }
            }
        }
    }
}
