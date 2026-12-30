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

using CommunityToolkit.Mvvm.ComponentModel;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Settings.Mcp.Clients;
using RevitLookup.Desktop.Settings.Mcp.Clients.Formats;

namespace RevitLookup.Desktop.Settings.Mcp;

/// <summary>
///     Represents the page that adds the MCP server to the AI clients and selects its tools.
/// </summary>
/// <param name="settings">The settings files of the clients.</param>
/// <param name="serverSettings">The settings file of the server.</param>
/// <param name="timeProvider">The clock.</param>
internal sealed partial class McpPageViewModel(AiClientSettings settings, McpServerSettingsFile serverSettings, TimeProvider timeProvider) : SettingsPageViewModel
{
    private readonly AiClientViewModel[] _supportedClients = [.. settings.Clients.Select(client => new AiClientViewModel(client, settings))];

    /// <inheritdoc />
    public override string Name => "MCP Server";

    /// <inheritdoc />
    public override Symbol Icon => Symbol.PlugConnected;

    /// <inheritdoc />
    public override bool HasDefaults => false;

    /// <summary>
    ///     Gets the clients on this computer.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasClients))]
    public partial IReadOnlyList<AiClientViewModel> Clients { get; private set; } = [];

    /// <summary>
    ///     Gets a value indicating whether a supported client is on this computer.
    /// </summary>
    public bool HasClients => Clients.Count > 0;

    /// <summary>
    ///     Gets the text for the settings of a client that is not in the list.
    /// </summary>
    public string Configuration => new JsonFormat().Write("", settings.Entry).TrimEnd();

    /// <summary>
    ///     Gets the icon that confirms a copy of the <see cref="Configuration" />.
    /// </summary>
    public CopyConfirmation Confirmation { get; } = new(timeProvider);

    /// <summary>
    ///     Gets the tools of the server.
    /// </summary>
    public IReadOnlyList<McpToolViewModel> Tools { get; } =
    [
        new(serverSettings) { Name = "sessions", Icon = Symbol.WindowMultiple, Description = "List the running Revit sessions and open documents" },
        new(serverSettings) { Name = "find", Icon = Symbol.Search, Description = "Find elements by category, class, or parameter" },
        new(serverSettings) { Name = "get", Icon = Symbol.TextBulletListSquare, Description = "Read elements, their parameters, and API members" },
        new(serverSettings) { Name = "set", Icon = Symbol.Edit, Description = "Change parameters", ChangesModel = true },
        new(serverSettings) { Name = "run", Icon = Symbol.Script, Description = "Run C# scripts in Revit", ChangesModel = true }
    ];

    /// <summary>
    ///     Finds the clients on this computer and reads all settings for a page that the user opens.
    /// </summary>
    public void Open()
    {
        Read(static client => client.Open());
    }

    /// <summary>
    ///     Finds the clients on this computer and reads all settings again.
    /// </summary>
    public void Refresh()
    {
        Read(static client => client.Refresh());
    }

    private void Read(Action<AiClientViewModel> read)
    {
        var clients = _supportedClients.Where(static client => client.IsInstalled).ToArray();
        foreach (var client in clients)
        {
            read(client);
        }

        var disabledTools = serverSettings.ReadDisabledTools();
        foreach (var tool in Tools)
        {
            tool.Refresh(disabledTools);
        }

        // An installation or a removal of RevitLookup changes the path of the program
        OnPropertyChanged(nameof(Configuration));

        // The same list preserves the focus and the open menu
        if (!clients.SequenceEqual(Clients))
        {
            Clients = clients;
        }
    }
}
