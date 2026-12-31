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
using Microsoft.Extensions.Logging;
using RevitLookup.Cli.Background;
using RevitLookup.Cli.Updates;
using RevitLookup.ServiceDefaults.Telemetry;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the command with which an add-in starts the background process.
/// </summary>
internal sealed class BackgroundCommand : Command
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="BackgroundCommand" /> class.
    /// </summary>
    public BackgroundCommand() : base("background", "Connect the open Revit sessions with the commands")
    {
        var revitVersion = new Argument<string>("version") { Description = "The year of Revit" };

        Hidden = true;
        Add(revitVersion);

        SetAction(parseResult =>
        {
            // TODO: Write the log of the background process to a file
            using var loggerFactory = TelemetryLoggerFactory.Create("cli");
            var logger = loggerFactory.CreateLogger(typeof(BackgroundProcess));
            var version = parseResult.GetRequiredValue(revitVersion);
            var table = new SessionTable();
            var updates = BackgroundUpdates.Create(version, () => table.GetSessions().Select(static session => session.ProcessId), logger);

            BackgroundProcess.Run(version, table, updates, TimeProvider.System, logger, CancellationToken.None);

            return CommandLine.Success;
        });
    }
}
