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
using RevitLookup.Cli.Model;
using RevitLookup.Cli.Output;
using RevitLookup.Cli.Sessions;

namespace RevitLookup.Cli.Mcp;

/// <summary>
///     Runs the MCP server, which gives an AI agent the commands of the program as tools.
/// </summary>
internal static class ModelServer
{
    private const string Instructions = "Reads and changes the model that is open in Autodesk Revit on this computer: elements, parameters, and the members of the Revit API.";

    /// <summary>
    ///     The names of the tools and their arguments, and the form of the tables.
    /// </summary>
    public static readonly CommandSyntax Syntax = new()
    {
        Find = $"'{FindTool.Name}'",
        Get = $"'{GetTool.Name}'",
        Session = $"'{ModelTool.SessionArgument}'",
        Limit = $"'{ModelTool.LimitArgument}'",
        Fields = $"'{ModelTool.FieldsArgument}'",
        FieldsHint = $"Call '{GetTool.Name}' without '{ModelTool.FieldsArgument}'",
        Commit = $"'{RunTool.CommitArgument}'",
        HasAlignedColumns = false
    };

    /// <summary>
    ///     Exchanges messages with a client until the client closes the transport.
    /// </summary>
    /// <param name="transport">The transport of the messages.</param>
    /// <param name="connector">The connector to the open Revit processes.</param>
    /// <param name="settingsFolder">The folder of the settings for all versions of Revit.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous run of the server.</returns>
    public static async Task RunAsync(ITransport transport, RevitConnector connector, string settingsFolder, CancellationToken cancellationToken)
    {
        using var tools = new ExposedTools(CreateTools(new ModelOperations(new SessionSelector(connector, Syntax), Syntax)), settingsFolder);

        await using var server = McpServer.Create(transport, new McpServerOptions
        {
            ServerInfo = new Implementation { Name = CommandSyntax.ProgramName, Title = "RevitLookup", Version = typeof(ModelServer).Assembly.GetName().Version!.ToString(fieldCount: 3) },
            ServerInstructions = Instructions,
            ToolCollection = tools.Collection,
            Filters = { Request = { CallToolFilters = { tools.RejectDisabled } } }
        });

        await server.RunAsync(cancellationToken);
    }

    /// <summary>
    ///     Creates the tools of the server.
    /// </summary>
    /// <param name="model">The open model.</param>
    /// <returns>The tools in the order of a typical task.</returns>
    public static IReadOnlyList<ModelTool> CreateTools(ModelOperations model)
    {
        return [new SessionsTool(model), new FindTool(model), new GetTool(model), new SetTool(model), new RunTool(model)];
    }
}
