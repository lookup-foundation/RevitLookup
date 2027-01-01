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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Desktop;
using RevitLookup.Backend.Sessions;
using RevitLookup.Contracts;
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

namespace RevitLookup.Backend.Connections;

/// <summary>
///     Creates the implementations of the contracts for each connection.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="scopeFactory">The factory of the service scopes.</param>
/// <remarks>
///     <para>Each connection has its own scope and therefore its own open objects. The end of the connection disposes the scope.</para>
///     <para>Any thread can call the methods.</para>
/// </remarks>
internal sealed class AddinContractsFactory<TDocument>(IServiceScopeFactory scopeFactory) where TDocument : class
{
    /// <summary>
    ///     Creates the contracts of a connection to the window process.
    /// </summary>
    /// <returns>The implementations. The commands of the ribbon open their objects through this connection.</returns>
    public AddinContracts CreateWindowContracts()
    {
        var scope = scopeFactory.CreateScope();
        var session = scope.ServiceProvider.GetRequiredService<WindowSession<TDocument>>();
        scope.ServiceProvider.GetRequiredService<WindowLauncher<TDocument>>().Connect(session);

        return CreateContracts(scope, session) with
        {
            Geometry = scope.ServiceProvider.GetRequiredService<IGeometry>(),
            Updates = scope.ServiceProvider.GetRequiredService<IUpdates>()
        };
    }

    /// <summary>
    ///     Creates the contracts of a connection to the command line.
    /// </summary>
    /// <returns>The implementations without the shapes in the views and without the update.</returns>
    public AddinContracts CreateCommandContracts()
    {
        var scope = scopeFactory.CreateScope();

        return CreateContracts(scope, scope.ServiceProvider.GetRequiredService<ISession>());
    }

    private static AddinContracts CreateContracts(IServiceScope scope, ISession session)
    {
        return new AddinContracts
        {
            Session = session,
            Tree = scope.ServiceProvider.GetRequiredService<ITree>(),
            Inspection = scope.ServiceProvider.GetRequiredService<IInspection>(),
            Search = scope.ServiceProvider.GetRequiredService<ISearch>(),
            Selection = scope.ServiceProvider.GetRequiredService<ISelection>(),
            Editing = scope.ServiceProvider.GetRequiredService<IEditing>(),
            Events = scope.ServiceProvider.GetRequiredService<IEvents>(),
            Modules = scope.ServiceProvider.GetRequiredService<IModules>(),
            Identifiers = scope.ServiceProvider.GetRequiredService<IIdentifiers>(),
            Scripts = scope.ServiceProvider.GetService<IScripts>(),
            Owner = scope
        };
    }
}
