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

using System.Reflection;
using RevitLookup.Contracts.Background;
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
using StreamJsonRpc;

namespace RevitLookup.Contracts.Tests;

internal sealed class ContractNameTests
{
    [Test]
    [Arguments(typeof(ISession), "initialize", "session/getConfiguration", "session/stateChanged", "session/unitsChanged", "session/windowRequested")]
    [Arguments(typeof(ITree), "tree/getRoots", "tree/getChildren", "tree/getObjects", "tree/getBranches", "tree/find")]
    [Arguments(typeof(IInspection), "inspection/open", "inspection/describe", "inspection/getItems", "inspection/getMembers", "inspection/readMembers", "inspection/evaluate", "inspection/getPreview", "inspection/convert", "inspection/runAction", "inspection/release")]
    [Arguments(typeof(ISearch), "search/find")]
    [Arguments(typeof(IEditing), "editing/write", "editing/delete")]
    [Arguments(typeof(ISelection), "selection/select", "selection/show", "selection/pick", "selection/changed")]
    [Arguments(typeof(IGeometry), "geometry/draw", "geometry/hide", "geometry/changed")]
    [Arguments(typeof(IEvents), "events/getNames", "events/subscribe", "events/raised")]
    [Arguments(typeof(IModules), "modules/get")]
    [Arguments(typeof(IIdentifiers), "identifiers/getClasses", "identifiers/read")]
    [Arguments(typeof(IScripts), "scripts/getReferences", "scripts/run")]
    [Arguments(typeof(IUpdates), "updates/getState", "updates/check", "updates/download", "updates/install", "updates/cancel", "updates/stateChanged")]
    [Arguments(typeof(ISessionTable), "sessionTable/register", "sessionTable/list", "sessionTable/connect")]
    [Arguments(typeof(IClientConnector), "client/connect")]
    public async Task Names_Contract_MatchProtocol(Type contract, params string[] names)
    {
        // Act
        var methodNames = contract.GetMethods()
            .Where(method => !method.IsSpecialName)
            .Select(method => method.GetCustomAttribute<JsonRpcMethodAttribute>()?.Name ?? method.Name);

        var eventNames = contract.GetEvents()
            .Select(contractEvent => contractEvent.GetCustomAttribute<JsonRpcEventAttribute>()?.Name ?? contractEvent.Name);

        // Assert
        await Assert.That(methodNames.Concat(eventNames)).IsEquivalentTo(names);
    }

    [Test]
    public async Task Contracts_Assembly_HaveNameTests()
    {
        // Arrange
        var testedContracts = typeof(ContractNameTests).GetMethod(nameof(Names_Contract_MatchProtocol))!
            .GetCustomAttributes<ArgumentsAttribute>()
            .Select(arguments => (Type)arguments.Values[0]!);

        // Act
        var contracts = typeof(ISession).Assembly.GetTypes().Where(type => type.IsDefined(typeof(JsonRpcContractAttribute)));

        // Assert
        await Assert.That(contracts).IsEquivalentTo(testedContracts);
    }
}
