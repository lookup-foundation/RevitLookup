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

using Autodesk.Revit.UI;
using Microsoft.Extensions.Logging;
using Nerdbank.Streams;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates;
using RevitLookup.Inspection;
using RevitLookup.Inspection.EntryPoints;
using RevitLookup.Inspection.Identifiers;
using RevitLookup.Inspection.Values;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.Revit.Events;
using RevitLookup.Playground.Revit.Geometry;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Scripts;
using RevitLookup.Playground.Revit.Search;
using RevitLookup.Playground.Revit.Selection;
using RevitLookup.Playground.Revit.Sessions;
using RevitLookup.Playground.Revit.Tools;
using RevitLookup.Playground.Revit.Tree;
using RevitLookup.Playground.Revit.Updates;
using RevitLookup.Sessions;

namespace RevitLookup.Playground.Revit;

/// <summary>
///     Represents the add-in of an emulated Revit.
/// </summary>
/// <remarks>The emulator gives the contracts to the window process. A test of the window connects in the same process.</remarks>
internal sealed class EmulatedAddin : IDisposable
{
    private readonly RevitFolders _folders;
    private readonly ILogger _logger;
    private readonly OpenObjects<Document> _objects;
    private readonly RevitQueue _queue;
    private readonly EmulatedThread _thread;
    private readonly TimeProvider _timeProvider;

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

        Revit = new EmulatedRevit(revitVersion, modelSize, timeProvider);

        EntryPoints = new RevitEntryPoints(new RunningRevit(new UIControlledApplication(Revit.Session)));
        var identifiers = new RevitIdentifiers(revitVersion);

        _timeProvider = timeProvider;
        _thread = new EmulatedThread(Revit, timeProvider);
        _queue = new RevitQueue(_thread, timeProvider);
        Model = new RevitModel(new RevitSession(Revit.Session), EntryPoints, identifiers, new RevitUnits());
        _objects = new OpenObjects<Document>(_queue, Model);
        _folders = new RevitFolders(revitVersion);

        CommandSession = new EmulatedSession(Revit, _objects, productVersion);
        Session = new EmulatedSession(Revit, _objects, productVersion);
        Selection = new EmulatedSelection(Revit, _queue, _objects, Session);
        Events = new EmulatedEvents(Revit, Selection, _objects, timeProvider);
        Geometry = new EmulatedGeometry(Revit, _queue, _objects, Session);
        Contracts = new AddinContracts
        {
            Session = Session,
            Tree = new EmulatedTree(Revit, _queue, _objects, EntryPoints),
            Inspection = new WindowInspection(new RevitInspection<Document>(_objects, timeProvider)),
            Search = new EmulatedSearch(Revit, _queue, _objects),
            Editing = new RevitEditing<Document>(_objects, timeProvider),
            Selection = Selection,
            Geometry = Geometry,
            Events = Events,
            Tools = new EmulatedTools(Revit, _queue, _objects, identifiers, _folders, productVersion),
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
    ///     Gets the objects of Revit that the contracts read.
    /// </summary>
    public IRevitModel<Document> Model { get; }

    /// <summary>
    ///     Gets the objects of Revit that open without a document.
    /// </summary>
    public IRevitEntryPoints EntryPoints { get; }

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
        var objects = new OpenObjects<Document>(_queue, Model);

        return new AddinContracts
        {
            Session = CommandSession,
            Inspection = new RevitInspection<Document>(objects, _timeProvider),
            Search = new EmulatedSearch(Revit, _queue, objects),
            Editing = new RevitEditing<Document>(objects, _timeProvider),
            Scripts = EmulatedSession.GetCapabilities(Revit.Session.RevitVersion).Contains(RevitCapability.Scripts) ? new EmulatedScripts(Revit, _queue, objects) : null
        };
    }

    /// <summary>
    ///     Determines whether a number of requests wait for the clock, a dialog, or a command.
    /// </summary>
    /// <param name="requestCount">The number of the requests without a response.</param>
    /// <returns><see langword="true" /> if Revit sends no response before the clock advances or a person closes the dialog; otherwise, <see langword="false" />.</returns>
    public bool IsWaiting(int requestCount)
    {
        return requestCount is 0 || (_queue.RequestCount >= requestCount && _thread.IsWaiting);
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
        _objects.Dispose();
        _queue.Dispose();
        _folders.Dispose();
    }
}
