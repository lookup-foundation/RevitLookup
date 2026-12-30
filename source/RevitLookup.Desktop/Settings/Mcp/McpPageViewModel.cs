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
using RevitLookup.Desktop.Settings.Mcp.Clients;
using RevitLookup.Desktop.Settings.Mcp.Clients.Formats;

namespace RevitLookup.Desktop.Settings.Mcp;

/// <summary>
///     Represents the page that adds the MCP server to the AI clients.
/// </summary>
/// <param name="settings">The settings files of the clients.</param>
internal sealed partial class McpPageViewModel(AiClientSettings settings) : SettingsPageViewModel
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
    ///     Gets the tools of the server.
    /// </summary>
    public IReadOnlyList<McpTool> Tools { get; } =
    [
        new("sessions", "Lists the running Revit sessions and their open documents"),
        new("find", "Finds elements by category, class, or the value of a parameter"),
        new("get", "Reads elements, their parameters, and the members of the Revit API"),
        new("set", "Changes parameters of elements in one transaction", ChangesModel: true),
        new("run", "Runs a C# script inside Revit", ChangesModel: true)
    ];

    /// <summary>
    ///     Finds the clients on this computer and reads their settings for a page that the user opens.
    /// </summary>
    public void Open()
    {
        Read(static client => client.Open());
    }

    /// <summary>
    ///     Finds the clients on this computer and reads their settings again.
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

        // An installation or a removal of RevitLookup changes the path of the program
        OnPropertyChanged(nameof(Configuration));

        // The same list preserves the focus and the open menu
        if (!clients.SequenceEqual(Clients))
        {
            Clients = clients;
        }
    }
}
