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

using System.CommandLine;
using ModelContextProtocol.Server;
using RevitLookup.Cli.Mcp;
using RevitLookup.Cli.Output;
using RevitLookup.Cli.Sessions;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the command with which an AI client starts the MCP server.
/// </summary>
internal sealed class McpCommand : Command
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="McpCommand" /> class.
    /// </summary>
    /// <param name="connector">The connector to the open Revit processes.</param>
    public McpCommand(RevitConnector connector) : base("mcp", "Start the MCP server for an AI client")
    {
        SetAction(async (_, cancellationToken) =>
        {
            await using var transport = new StdioServerTransport(CommandSyntax.ProgramName);
            await ModelServer.RunAsync(transport, connector, ProductFolderOptions.FromEnvironment(BuildEnvironment.Name).RoamingDataPath, cancellationToken);

            return ExitCode.Success;
        });
    }
}
