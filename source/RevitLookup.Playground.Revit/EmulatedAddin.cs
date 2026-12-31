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
using RevitLookup.Backend.Desktop;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Scripts;
using RevitLookup.Backend.Search;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Threading;
using RevitLookup.Backend.Tree;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates;
using RevitLookup.Geometry.Rendering;
using RevitLookup.Inspection;
using RevitLookup.Inspection.Elements;
using RevitLookup.Inspection.EntryPoints;
using RevitLookup.Inspection.Identifiers;
using RevitLookup.Inspection.Values;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.Revit.Events;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Samples;
using RevitLookup.Playground.Revit.Scripts;
using RevitLookup.Playground.Revit.Selection;
using RevitLookup.Playground.Revit.Sessions;
using RevitLookup.Playground.Revit.Tools;
using RevitLookup.Playground.Revit.Updates;
using RevitLookup.Scripts;
using RevitLookup.Selection;
using RevitLookup.Sessions;
using RevitLookup.Threading;

namespace RevitLookup.Playground.Revit;

/// <summary>
///     Represents the add-in of an emulated Revit.
/// </summary>
/// <remarks>The emulator gives the contracts to the window process. A test of the window connects in the same process.</remarks>
internal sealed class EmulatedAddin : IDisposable
{
    private readonly RevitElements _elements;
    private readonly RevitFolders _folders;
    private readonly RevitIdentifiers _identifiers;
    private readonly ILogger _logger;
    private readonly string _productVersion;
    private readonly RevitQueue _queue;
    private readonly WindowSelection _selection;
    private readonly RevitThread _thread;
    private readonly TimeProvider _timeProvider;
    private readonly RevitTransactions _transactions;
    private readonly IUpdates _updates;
    private readonly RevitViews _views;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedAddin" /> class.
    /// </summary>
    /// <param name="revitVersion">One of <see cref="RevitVersions" />.</param>
    /// <param name="modelSize">The size of the open project, or <see langword="null" /> for a Revit without a document.</param>
    /// <param name="timeProvider">The clock of the delays, the time limits, and the events.</param>
    /// <param name="logger">The logger of the connections.</param>
    /// <param name="updates">The installed RevitLookup, or <see langword="null" /> for the first version without a background process.</param>
    /// <param name="process">The window process, or <see langword="null" /> for a window in the same process.</param>
    public EmulatedAddin(int revitVersion, ModelSize? modelSize, TimeProvider timeProvider, ILogger logger, EmulatedUpdates? updates = null, IWindowProcess? process = null)
    {
        _logger = logger;
        _timeProvider = timeProvider;
        _productVersion = $"{updates?.LoadedVersion ?? ReleaseCatalog.FirstVersion}";
        _updates = updates?.Contract ?? new UpdateRelay(EmulatedUpdates.ConnectionTimeout, timeProvider);
        _folders = new RevitFolders(revitVersion);
        _identifiers = new RevitIdentifiers(revitVersion);

        Revit = new EmulatedRevit(revitVersion, timeProvider);
        Selection = new EmulatedSelection(Revit);
        Events = new EmulatedEvents(Revit);

        var application = new UIControlledApplication(Revit.Session);
        var session = new RevitSession(Revit.Session);
        _thread = new RevitThread(Revit, timeProvider);
        _queue = new RevitQueue(_thread, timeProvider);
        Session = new EmulatedSession(Revit, _queue, _productVersion);
        EntryPoints = new SampleEntryPoints(new RevitEntryPoints(new RunningRevit(application)), Revit.Session);
        Model = new RevitModel(session, EntryPoints, _identifiers, new RevitUnits());
        _elements = new RevitElements(application.ControlledApplication, session);
        _selection = new WindowSelection(application, _thread, Model);
        _views = new RevitViews(session);
        _transactions = new RevitTransactions(session);
        Window = new WindowOpener<Document>(process ?? new ConnectedWindow(), Model, _elements, _selection, logger);

        if (modelSize is { } size)
        {
            Revit.OpenDocument(size);
        }
    }

    /// <summary>
    ///     An event that is raised when a window process receives its contracts.
    /// </summary>
    public event EventHandler<AddinContracts>? WindowConnected;

    /// <summary>
    ///     Gets the versions of Revit that the emulator emulates.
    /// </summary>
    public static IReadOnlyList<int> RevitVersions { get; } = [2021, 2022, 2023, 2024, 2025, 2026, 2027];

    /// <summary>
    ///     Gets the Revit with the state that a developer changes.
    /// </summary>
    public EmulatedRevit Revit { get; }

    /// <summary>
    ///     Gets the objects that the API of this Revit starts from, and the samples.
    /// </summary>
    public SampleEntryPoints EntryPoints { get; }

    /// <summary>
    ///     Gets the documents with their objects.
    /// </summary>
    public RevitModel Model { get; }

    /// <summary>
    ///     Gets the versions, the capabilities, and the state of Revit.
    /// </summary>
    public EmulatedSession Session { get; }

    /// <summary>
    ///     Gets the actions of a person in the views of Revit.
    /// </summary>
    public EmulatedSelection Selection { get; }

    /// <summary>
    ///     Gets the events of Revit.
    /// </summary>
    public EmulatedEvents Events { get; }

    /// <summary>
    ///     Gets the object that opens the window for the commands on the ribbon.
    /// </summary>
    public WindowOpener<Document> Window { get; }

    /// <summary>
    ///     Opens objects in the window.
    /// </summary>
    /// <param name="values">The elements, the documents, or the objects without a document.</param>
    /// <returns>A task that represents the asynchronous open operation.</returns>
    public Task OpenWindowAsync(params IEnumerable<object> values)
    {
        return Window.OpenAsync(Revit.Run(() => values.Select(value => new InspectedSource<Document>(value, Model.GetDocument(value), Model.GetPathStart(value) ?? string.Empty)).ToArray()));
    }

    /// <summary>
    ///     Creates the contracts of a new connection to the window process.
    /// </summary>
    /// <returns>The implementations with separate identifiers of the objects.</returns>
    public AddinContracts CreateWindowContracts()
    {
        var objects = CreateObjects();
        var contracts = CreateContracts(objects, Window.CreateSession(new EmulatedSession(Revit, _queue, _productVersion) { ShouldReportWait = true }, objects), new RevitGeometry<Document>(objects, _views, _logger), _updates);
        WindowConnected?.Invoke(this, contracts);

        return contracts;
    }

    /// <summary>
    ///     Creates the contracts that one command of the command line calls.
    /// </summary>
    /// <returns>The implementations with separate identifiers of the objects.</returns>
    public AddinContracts CreateCommandContracts()
    {
        return CreateContracts(CreateObjects(), Session, geometry: null, updates: null);
    }

    /// <summary>
    ///     Determines whether a number of requests wait for the clock, a dialog, or a command.
    /// </summary>
    /// <param name="requestCount">The number of the requests without a response.</param>
    /// <returns><see langword="true" /> if Revit sends no response before the clock advances or a person closes the dialog; otherwise, <see langword="false" />.</returns>
    public bool IsWaiting(int requestCount)
    {
        var queuedCount = _queue.RequestCount;

        return queuedCount >= requestCount && (queuedCount is 0 || _thread.IsWaiting);
    }

    /// <summary>
    ///     Opens a connection in the same process.
    /// </summary>
    /// <param name="contracts">The contracts of the connection, or <see langword="null" /> for new ones.</param>
    /// <returns>The stream of the client.</returns>
    /// <remarks>The connection closes when the caller disposes the stream.</remarks>
    public Stream Connect(AddinContracts? contracts = null)
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();
        AddinServer.Open(addinStream, contracts ?? CreateWindowContracts(), _logger);

        return clientStream;
    }

    /// <inheritdoc />
    /// <remarks>The add-in deletes the files with the settings of Revit.</remarks>
    public void Dispose()
    {
        Selection.CompletePick(isCanceled: true);
        _queue.Dispose();
        _folders.Dispose();
    }

    private OpenObjects<Document> CreateObjects()
    {
        return new OpenObjects<Document>(_queue, Model, _selection, Revit.Session.WaitForMember);
    }

    private AddinContracts CreateContracts(OpenObjects<Document> objects, ISession session, IGeometry? geometry, IUpdates? updates)
    {
        var revitVersion = Revit.Session.RevitVersion;

        return new AddinContracts
        {
            Session = session,
            Tree = new RevitTree<Document>(objects, _elements, EntryPoints),
            Inspection = new RevitInspection<Document>(objects, _timeProvider),
            Search = new RevitSearch<Document>(objects, _elements),
            Selection = new RevitSelection<Document>(objects, _selection),
            Geometry = geometry,
            Editing = new RevitEditing<Document>(objects, _timeProvider),
            Events = new RevitEvents<Document>(objects, Events, Events.FindCaller, _timeProvider),
            Tools = new EmulatedTools(Revit, _queue, objects, _identifiers, _folders, _productVersion),
            Updates = updates,
            Scripts = EmulatedSession.GetCapabilities(revitVersion).Contains(RevitCapability.Scripts) ? new RevitScripts<Document>(objects, _transactions, $"{revitVersion}", typeof(EmulatedModel).Assembly) : null
        };
    }

    /// <summary>
    ///     Represents a window that a test connects in the same process.
    /// </summary>
    private sealed class ConnectedWindow : IWindowProcess
    {
        /// <inheritdoc />
        public Task<bool> StartAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(true);
        }

        /// <inheritdoc />
        public void AllowForeground()
        {
        }
    }
}
