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

using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Updates;

namespace RevitLookup.Cli.Background;

/// <summary>
///     Runs the background process of one Revit version.
/// </summary>
internal static partial class BackgroundProcess
{
    /// <summary>
    ///     The time to wait for the end of the previous background process.
    /// </summary>
    /// <remarks>The value is the default of <see href="https://learn.microsoft.com/dotnet/api/microsoft.extensions.hosting.hostoptions.shutdowntimeout">HostOptions.ShutdownTimeout</see>.</remarks>
    private static readonly TimeSpan PreviousProcessTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     Connects the open Revit processes with the commands until five minutes after the last connection.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <param name="table">The table of the connections.</param>
    /// <param name="updates">The update of RevitLookup, or <see langword="null" /> if the program is outside an installation.</param>
    /// <param name="timeProvider">The clock of the timeouts.</param>
    /// <param name="logger">The logger of the connections.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to close all connections and to end the work.</param>
    /// <remarks>If another process already does this work, the method ends without a connection. The method blocks its thread, because the thread owns the mutex of the process.</remarks>
    public static void Run(string revitVersion, SessionTable table, UpdateService? updates, TimeProvider timeProvider, ILogger logger, CancellationToken cancellationToken)
    {
        var pipeName = BackgroundPipeName.Create(revitVersion);
        using var instance = BackgroundInstance.Acquire(pipeName, PreviousProcessTimeout);

        if (instance is null)
        {
            return;
        }

        LogStarted(logger, revitVersion);
        var server = new BackgroundServer(pipeName, table, updates, timeProvider, logger);

        server.RunAsync(cancellationToken)
            .GetAwaiter()
            .GetResult();
    }

    [LoggerMessage(LogLevel.Information, "The background process of Revit {RevitVersion} is started")]
    private static partial void LogStarted(ILogger logger, string revitVersion);
}
