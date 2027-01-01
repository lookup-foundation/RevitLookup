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

using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Identifiers;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Modules;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tree;
using RevitLookup.Contracts.Updates;

namespace RevitLookup.Contracts;

/// <summary>
///     Represents the implementations of the contracts in the add-in.
/// </summary>
/// <remarks>If a contract has no implementation, its requests fail with <see cref="StreamJsonRpc.RemoteMethodNotFoundException" />.</remarks>
public sealed record AddinContracts
{
    /// <summary>
    ///     Gets or initializes the implementation of the handshake, the state of Revit, and the files with its settings.
    /// </summary>
    public required ISession Session { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the tree.
    /// </summary>
    public ITree? Tree { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the objects, their members, and their commands.
    /// </summary>
    public IInspection? Inspection { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the search.
    /// </summary>
    public ISearch? Search { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the changes of a model.
    /// </summary>
    public IEditing? Editing { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the selection.
    /// </summary>
    public ISelection? Selection { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the shapes.
    /// </summary>
    public IGeometry? Geometry { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the event log.
    /// </summary>
    public IEvents? Events { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the modules.
    /// </summary>
    public IModules? Modules { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the identifiers.
    /// </summary>
    public IIdentifiers? Identifiers { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the scripts.
    /// </summary>
    public IScripts? Scripts { get; init; }

    /// <summary>
    ///     Gets or initializes the implementation of the update.
    /// </summary>
    public IUpdates? Updates { get; init; }

    /// <summary>
    ///     Gets or initializes the owner of the implementations, or <see langword="null" /> if they exist after the end of the connection.
    /// </summary>
    /// <remarks>The end of the connection disposes the owner, and the owner disposes the implementations.</remarks>
    public IDisposable? Owner { get; init; }
}
