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
using RevitLookup.Playground.Editing;
using RevitLookup.Playground.Events;
using RevitLookup.Playground.Geometry;
using RevitLookup.Playground.Inspection;
using RevitLookup.Playground.Model;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Search;
using RevitLookup.Playground.Selection;
using RevitLookup.Playground.Sessions;
using RevitLookup.Playground.Tools;
using RevitLookup.Playground.Tree;

namespace RevitLookup.Playground;

/// <summary>
///     Represents the add-in of an emulated Revit.
/// </summary>
/// <remarks>The playground gives the contracts to the window process. A test of the window connects in the same process.</remarks>
internal sealed class EmulatedAddin
{
    private readonly ILogger _logger;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedAddin" /> class.
    /// </summary>
    /// <param name="revitVersion">One of <see cref="RevitVersions" />.</param>
    /// <param name="modelSize">The size of the document.</param>
    /// <param name="timeProvider">The clock of the delays, the time limits, and the events.</param>
    /// <param name="logger">The logger of the connections.</param>
    public EmulatedAddin(int revitVersion, ModelSize modelSize, TimeProvider timeProvider, ILogger logger)
    {
        _logger = logger;

        Revit = new EmulatedRevit(revitVersion, modelSize);

        var queue = new RequestQueue(Revit, timeProvider);
        var objects = new OpenObjects();
        var members = new ObjectMembers(Revit.Catalog);
        var defaultValues = new DefaultValues(Revit.Session, Revit.Catalog);
        var reader = new ObjectReader(Revit.Session, objects, members, defaultValues);
        var evaluator = new MemberEvaluator(Revit, members, reader, defaultValues);

        Session = new EmulatedSession(Revit, objects);
        Selection = new EmulatedSelection(Revit, queue, objects, reader);
        Contracts = new AddinContracts
        {
            Session = Session,
            Tree = new EmulatedTree(Revit, queue, objects, reader),
            Inspection = new EmulatedInspection(Revit, queue, objects, members, reader, evaluator),
            Search = new EmulatedSearch(Revit, queue, objects, reader),
            Editing = new EmulatedEditing(Revit, queue, objects, reader),
            Selection = Selection,
            Geometry = new EmulatedGeometry(Revit, queue, objects),
            Events = new EmulatedEvents(Revit, Selection, objects, timeProvider),
            Tools = new EmulatedTools(Revit, queue, objects)
        };
    }

    /// <summary>
    ///     Gets the versions of Revit that the playground emulates.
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
    ///     Gets the implementations of the contracts.
    /// </summary>
    public AddinContracts Contracts { get; }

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
}
