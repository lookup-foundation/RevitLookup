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
using Nerdbank.Streams;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Events;
using RevitLookup.Playground.Revit.Geometry;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Scripts;
using RevitLookup.Playground.Revit.Search;
using RevitLookup.Playground.Revit.Selection;
using RevitLookup.Playground.Revit.Sessions;
using RevitLookup.Playground.Revit.Tools;
using RevitLookup.Playground.Revit.Tree;
using RevitLookup.Playground.Revit.Updates;

namespace RevitLookup.Playground.Revit;

/// <summary>
///     Represents the add-in of an emulated Revit.
/// </summary>
/// <remarks>The emulator gives the contracts to the window process. A test of the window connects in the same process.</remarks>
internal sealed class EmulatedAddin : IDisposable
{
    private readonly DefaultValues _defaultValues;
    private readonly RevitFolders _folders;
    private readonly ILogger _logger;
    private readonly ObjectMembers _members;
    private readonly RequestQueue _queue;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedAddin" /> class.
    /// </summary>
    /// <param name="revitVersion">One of <see cref="RevitVersions" />.</param>
    /// <param name="modelSize">The size of the document.</param>
    /// <param name="timeProvider">The clock of the delays, the time limits, and the events.</param>
    /// <param name="logger">The logger of the connections.</param>
    /// <param name="updates">The installed RevitLookup, or <see langword="null" /> for the first version without a background process.</param>
    public EmulatedAddin(int revitVersion, ModelSize modelSize, TimeProvider timeProvider, ILogger logger, EmulatedUpdates? updates = null)
    {
        _logger = logger;
        var productVersion = $"{updates?.LoadedVersion ?? ReleaseCatalog.FirstVersion}";

        Revit = new EmulatedRevit(revitVersion, modelSize);

        _queue = new RequestQueue(Revit, timeProvider);
        _members = new ObjectMembers(Revit.Catalog);
        _defaultValues = new DefaultValues(Revit.Session, Revit.Catalog);
        _folders = new RevitFolders(revitVersion);

        var objects = new OpenObjects();
        var reader = new ObjectReader(Revit.Session, objects, _members, _defaultValues);
        var evaluator = new MemberEvaluator(Revit, _members, reader, _defaultValues);

        CommandSession = new EmulatedSession(Revit, new OpenObjects(), productVersion);
        Session = new EmulatedSession(Revit, objects, productVersion);
        Selection = new EmulatedSelection(Revit, _queue, objects, reader);
        Events = new EmulatedEvents(Revit, Selection, objects, timeProvider);
        Geometry = new EmulatedGeometry(Revit, _queue, objects);
        Contracts = new AddinContracts
        {
            Session = Session,
            Tree = new EmulatedTree(Revit, _queue, objects, reader),
            Inspection = new EmulatedInspection(Revit, _queue, objects, _members, reader, evaluator),
            Search = new EmulatedSearch(Revit, _queue, objects, reader),
            Editing = new EmulatedEditing(Revit, _queue, objects, reader),
            Selection = Selection,
            Geometry = Geometry,
            Events = Events,
            Tools = new EmulatedTools(Revit, _queue, objects, reader, Selection, _folders, productVersion),
            Updates = updates?.Contract ?? new UpdateRelay(EmulatedUpdates.ConnectionTimeout, timeProvider)
        };
    }

    /// <summary>
    ///     Gets the versions of Revit that the emulator emulates.
    /// </summary>
    public static IReadOnlyList<int> RevitVersions { get; } = [2021, 2022, 2023, 2024, 2025, 2026, 2027];

    /// <summary>
    ///     Gets the Revit with the state that a developer changes.
    /// </summary>
    public EmulatedRevit Revit { get; }

    /// <summary>
    ///     Gets the session, which requests the window.
    /// </summary>
    public EmulatedSession Session { get; }

    /// <summary>
    ///     Gets the selection in Revit.
    /// </summary>
    public EmulatedSelection Selection { get; }

    /// <summary>
    ///     Gets the shapes in the views of Revit.
    /// </summary>
    public EmulatedGeometry Geometry { get; }

    /// <summary>
    ///     Gets the events of Revit.
    /// </summary>
    public EmulatedEvents Events { get; }

    /// <summary>
    ///     Gets the session that the commands of the command line share.
    /// </summary>
    public EmulatedSession CommandSession { get; }

    /// <summary>
    ///     Gets the implementations of the contracts for the window.
    /// </summary>
    public AddinContracts Contracts { get; }

    /// <summary>
    ///     Creates the contracts that one command of the command line calls.
    /// </summary>
    /// <returns>The implementations with separate identifiers of the objects.</returns>
    public AddinContracts CreateCommandContracts()
    {
        var objects = new OpenObjects();
        var reader = new ObjectReader(Revit.Session, objects, _members, _defaultValues);

        return new AddinContracts
        {
            Session = CommandSession,
            Inspection = new EmulatedInspection(Revit, _queue, objects, _members, reader, new MemberEvaluator(Revit, _members, reader, _defaultValues)),
            Search = new EmulatedSearch(Revit, _queue, objects, reader),
            Editing = new EmulatedEditing(Revit, _queue, objects, reader),
            Scripts = EmulatedSession.GetCapabilities(Revit.Session.RevitVersion).Contains(RevitCapability.Scripts) ? new EmulatedScripts(Revit, _queue, objects, reader, _members) : null
        };
    }

    /// <summary>
    ///     Opens a connection in the same process.
    /// </summary>
    /// <returns>The stream of the client.</returns>
    /// <remarks>The connection closes when the caller disposes the stream.</remarks>
    public Stream Connect()
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();
        AddinServer.Open(addinStream, Contracts, _logger);

        return clientStream;
    }

    /// <inheritdoc />
    /// <remarks>The add-in deletes the files with the settings of Revit.</remarks>
    public void Dispose()
    {
        _folders.Dispose();
    }
}
