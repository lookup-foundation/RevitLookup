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

using System.Globalization;
using System.Collections.Concurrent;
using Autodesk.Revit.DB;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Cli.Tests.Inspection;
using RevitLookup.Contracts;
using RevitLookup.Ipc.Background;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Testing.Sessions;

namespace RevitLookup.Cli.Tests;

/// <summary>
///     Represents an emulated Revit with its connection to the registry.
/// </summary>
internal sealed class RegisteredRevit : IDisposable
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="RegisteredRevit" /> class.
    /// </summary>
    /// <param name="revitVersion">The version, which is a part of the name of the pipe.</param>
    /// <param name="processId">The identifier of the process in the registry.</param>
    /// <param name="executablePath">The path of the background process.</param>
    /// <param name="timeProvider">The clock of the attempts.</param>
    /// <param name="logger">The logger of the connection.</param>
    /// <param name="year">The year of the emulated Revit, or <see langword="null" /> for the latest one.</param>
    /// <param name="revitClock">The clock of the emulated Revit, or <see langword="null" /> for the clock of the operating system.</param>
    public RegisteredRevit(string revitVersion, int processId, string executablePath, TimeProvider timeProvider, ILogger logger, int? year = null, TimeProvider? revitClock = null)
    {
        Addin = new EmulatedAddin(year ?? EmulatedAddin.RevitVersions[^1], ModelSize.Medium, revitClock ?? TimeProvider.System, NullLoggerFactory.Instance);
        Connection = new SessionRegistryConnection(executablePath, ProductFolderOptions.FromEnvironment(BuildEnvironment.Name).Name, new TestSession(Addin.Session, revitVersion), CreateContracts, timeProvider, logger) { ProcessId = processId };
        Completion = Task.Run(() => Connection.RunAsync(CancellationToken.None));
    }

    /// <summary>
    ///     Gets the emulated add-in.
    /// </summary>
    public EmulatedAddin Addin { get; }

    /// <summary>
    ///     Gets the connection to the registry.
    /// </summary>
    public SessionRegistryConnection Connection { get; }

    /// <summary>
    ///     Gets the task that completes when the connection ends.
    /// </summary>
    public Task Completion { get; }

    /// <summary>
    ///     Gets the names of the requests for objects and members in the order of their arrival.
    /// </summary>
    public ConcurrentQueue<string> InspectionRequests { get; } = [];

    /// <summary>
    ///     Gets the walls of the open document.
    /// </summary>
    public IReadOnlyList<SampleWall> Walls => Addin.Revit.Session.ActiveDocument!.Walls;

    /// <summary>
    ///     Finds a wall of the open document.
    /// </summary>
    /// <param name="id">The ID of the wall.</param>
    /// <returns>The name of the type and the width in feet.</returns>
    public (string Name, string Width) GetWall(long id)
    {
        var wall = Walls.Single(wall => wall.Id == id);

        return (wall.Name, Convert.ToString(((Wall)wall.Object).Width, CultureInfo.InvariantCulture));
    }

    /// <inheritdoc />
    /// <remarks>The pipes close, as they do when Revit closes or crashes.</remarks>
    public void Dispose()
    {
        Connection.Dispose();
    }

    private AddinContracts CreateContracts()
    {
        var contracts = Addin.CreateCommandContracts();

        return contracts with { Inspection = RecordedInspection.Create(contracts.Inspection!, InspectionRequests) };
    }
}
