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
using Nerdbank.Streams;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Tools;
using RevitLookup.Tools;
using StreamJsonRpc;

namespace RevitLookup.Tests.Tools;

internal sealed class RevitToolsTests : IDisposable
{
    private readonly AddinClient _client;
    private readonly RevitConfiguration _configuration = new() { Path = "Revit.ini", DefaultPath = "UserDataCache/Revit.ini", JournalPath = "Journals/journal.0042.txt" };
    private readonly AddinServer _server;

    public RevitToolsTests()
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();
        _server = AddinServer.Open(addinStream, new AddinContracts { Session = new FakeSession(), Tools = new RevitTools(_configuration) }, NullLogger.Instance);
        _client = AddinClient.Open(clientStream, NullLogger.Instance);
    }

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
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
            await Assert.That(module.Name).IsEqualTo("RevitLookup.Tests");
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
        await Assert.That(names.IndexOf("RevitLookup.Tests")).IsLessThan(names.IndexOf("StreamJsonRpc"));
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
        var contexts = result.Modules.Where(static module => module.Name == "RevitLookup.Tests").Select(static module => module.LoadContext).ToArray();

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
}
