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

#if NET
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
#endif
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Nerdbank.Streams;
using RevitLookup.Backend.Tests.Threading;
using RevitLookup.Backend.Threading;
using RevitLookup.Backend.Tools;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tools;
using StreamJsonRpc;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Tools;

internal sealed class RevitToolsTests : IDisposable
{
    private readonly AddinClient _client;
    private readonly RevitConfiguration _configuration = new() { Path = "Revit.ini", DefaultPath = "UserDataCache/Revit.ini", JournalPath = "Journals/journal.0042.txt" };
    private readonly FakeRevitIdentifiers _identifiers;
    private readonly RevitQueue _queue;
    private readonly FakeRevitThread _revitThread = new();
    private readonly AddinServer _server;
    private readonly FakeTimeProvider _timeProvider = new();

    public RevitToolsTests()
    {
        _identifiers = new FakeRevitIdentifiers(_timeProvider);
        _queue = new RevitQueue(_revitThread, _timeProvider);
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();
        _server = AddinServer.Open(addinStream, new AddinContracts { Session = new FakeSession(), Tools = new RevitTools(_configuration, _queue, _identifiers) }, NullLogger.Instance);
        _client = AddinClient.Open(clientStream, NullLogger.Instance);
    }

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
        _queue.Dispose();
    }

    [Test]
    public async Task GetModules_LoadedAssembly_ReturnsItsNameAndPath(CancellationToken cancellationToken)
    {
        // Arrange
        var assembly = typeof(RevitToolsTests).Assembly;

        // Act
        var result = await _client.Tools.GetModulesAsync(cancellationToken);
        var module = result.Modules.First(module => module.FullName == assembly.FullName);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(module.Name).IsEqualTo("RevitLookup.Backend.Tests");
            await Assert.That(module.Version).IsEqualTo(assembly.GetName().Version!.ToString());
            await Assert.That(module.Path).IsEqualTo(assembly.Location);
        }
    }

    [Test]
    public async Task GetModules_SeveralAssemblies_ReturnsThemInTheOrderOfLoading(CancellationToken cancellationToken)
    {
        // Act
        var result = await _client.Tools.GetModulesAsync(cancellationToken);
        var names = result.Modules.Select(static module => module.Name).ToList();

        // Assert
        await Assert.That(names.IndexOf(typeof(object).Assembly.GetName().Name!)).IsEqualTo(0);
        await Assert.That(names.IndexOf("RevitLookup.Backend.Tests")).IsLessThan(names.IndexOf("StreamJsonRpc"));
    }

#if NET
    [Test]
    public async Task GetModules_AssemblyInSeveralContexts_ReturnsEachCopy(CancellationToken cancellationToken)
    {
        // Arrange
        var path = typeof(RevitToolsTests).Assembly.Location;
        var namedContext = new AssemblyLoadContext("Office Tools", isCollectible: true);
        var unnamedContext = new AssemblyLoadContext(name: null, isCollectible: true);
        namedContext.LoadFromAssemblyPath(path);
        unnamedContext.LoadFromAssemblyPath(path);

        // Act
        var result = await _client.Tools.GetModulesAsync(cancellationToken);
        var contexts = result.Modules.Where(static module => module.Name == "RevitLookup.Backend.Tests").Select(static module => module.LoadContext).ToArray();

        // Assert
        await Assert.That(contexts).Contains("Default");
        await Assert.That(contexts).Contains("Office Tools");
        await Assert.That(contexts).Contains(static context => context.StartsWith("System.Runtime.Loader.AssemblyLoadContext #", StringComparison.Ordinal));

        namedContext.Unload();
        unnamedContext.Unload();
    }

    [Test]
    public async Task GetModules_AssemblyFromMemory_HasNoPath(CancellationToken cancellationToken)
    {
        // Arrange
        var generatedAssembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Generated"), AssemblyBuilderAccess.Run);

        // Act
        var result = await _client.Tools.GetModulesAsync(cancellationToken);
        var module = result.Modules.Single(static module => module.Name == "Generated");

        // Assert
        await Assert.That(module.Path).IsNull();
        GC.KeepAlive(generatedAssembly);
    }
#endif

    [Test]
    public async Task GetIdentifiers_BlockedRevit_ReturnsNamesWithoutLabels(CancellationToken cancellationToken)
    {
        // Act
        var result = await _client.Tools.GetIdentifiersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Classes.Select(static item => item.Name)).IsEquivalentTo(["BuiltInParameter", "UnitTypeId"], CollectionOrdering.Matching);
            await Assert.That(result.Classes[0].Identifiers).IsEquivalentTo(
            [
                new ApiIdentifier { Name = "INVALID", Value = "-1" },
                new ApiIdentifier { Name = "ALL_MODEL_MARK", Value = "-1001203" },
                new ApiIdentifier { Name = "DOOR_NUMBER", Value = "-1001203" }
            ], CollectionOrdering.Matching);
            await Assert.That(_revitThread.HasPostedAction).IsFalse();
        }
    }

    [Test]
    public async Task ReadIdentifiers_RefusedLabel_ReturnsOtherLabels(CancellationToken cancellationToken)
    {
        // Arrange
        _identifiers.Labels["ALL_MODEL_MARK"] = "Mark";
        _identifiers.Labels["DOOR_NUMBER"] = "Mark";

        // Act
        var response = _client.Tools.ReadIdentifiersAsync(new ReadIdentifiersRequest { Class = "BuiltInParameter" }, cancellationToken);
        await RunRevitAsync(response, cancellationToken);
        var result = await response;

        // Assert
        await Assert.That(result.Identifiers.Select(static item => (item.Name, item.Label))).IsEquivalentTo(new (string, string?)[] { ("INVALID", null), ("ALL_MODEL_MARK", "Mark"), ("DOOR_NUMBER", "Mark") }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task ReadIdentifiers_TypeIds_ReturnsTheirTexts(CancellationToken cancellationToken)
    {
        // Act
        var response = _client.Tools.ReadIdentifiersAsync(new ReadIdentifiersRequest { Class = "UnitTypeId" }, cancellationToken);
        await RunRevitAsync(response, cancellationToken);
        var result = await response;

        // Assert
        await Assert.That(result.Identifiers.Single().Value).IsEqualTo("autodesk.unit.unit:Millimeters");
    }

    [Test]
    public async Task ReadIdentifiers_SlowLabels_ReturnsRevitItsThread(CancellationToken cancellationToken)
    {
        // Arrange
        _identifiers.ReadTime = TimeSpan.FromMilliseconds(40);

        // Act
        var response = _client.Tools.ReadIdentifiersAsync(new ReadIdentifiersRequest { Class = "BuiltInParameter" }, cancellationToken);
        var portionCount = await RunRevitAsync(response, cancellationToken);

        // Assert
        await Assert.That(portionCount).IsGreaterThanOrEqualTo(3);
    }

    [Test]
    public async Task ReadIdentifiers_UnknownClass_ThrowsNotFound(CancellationToken cancellationToken)
    {
        // Act
        var response = _client.Tools.ReadIdentifiersAsync(new ReadIdentifiersRequest { Class = "PostableCommand" }, cancellationToken);

        // Assert
        var exception = await Assert.That(async () => await response).Throws<RemoteInvocationException>();
        await Assert.That(exception!.DeserializedErrorData).IsEqualTo(new NotFoundError { MissingPart = "PostableCommand" });
    }

    [Test]
    public async Task GetConfiguration_ReturnsThePathsOfTheApplication(CancellationToken cancellationToken)
    {
        // Act
        var configuration = await _client.Tools.GetConfigurationAsync(cancellationToken);

        // Assert
        await Assert.That(configuration).IsEqualTo(_configuration);
    }

    [Test]
    public async Task RunAction_FailsWithUnknownMethod(CancellationToken cancellationToken)
    {
        // Act
        var request = _client.Tools.RunActionAsync(new RunActionRequest { ObjectId = "o:1", ActionId = "delete" }, cancellationToken);

        // Assert
        await Assert.That(async () => await request).Throws<RemoteMethodNotFoundException>();
    }

    private async Task<int> RunRevitAsync(Task response, CancellationToken cancellationToken)
    {
        var portionCount = 0;

        while (!response.IsCompleted)
        {
            portionCount += _revitThread.RunIdle() ? 1 : 0;
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }

        return portionCount;
    }
}
