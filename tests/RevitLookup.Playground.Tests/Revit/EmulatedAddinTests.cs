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
using Microsoft.Extensions.Logging.Abstractions;
using Nerdbank.Streams;
using RevitLookup.Backend.Desktop;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Ipc.Connections;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;

namespace RevitLookup.Playground.Tests.Revit;

internal sealed class EmulatedAddinTests
{
    private const string Wall = "875211";

    [Test]
    public async Task Connection_AnotherClientCloses_RespondsWithItsObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var addin = new EmulatedAddin(2027, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
        var (closedServer, closedClient) = Connect(addin);
        var (server, client) = Connect(addin);
        await DrawWallAsync(closedClient, cancellationToken);
        var wall = await DrawWallAsync(client, cancellationToken);

        // Act
        closedClient.Dispose();
        await closedServer.Completion.WaitAsync(cancellationToken);
        var descriptions = await client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);

        // Assert
        using (server)
        using (client)
        using (Assert.Multiple())
        {
            await Assert.That(descriptions.Objects[0].Element).IsEqualTo(wall.Element);
            await Assert.That(addin.Revit.Session.Shapes).HasSingleItem().Because("Revit removes the shapes of a closed connection before it responds to the next request");
        }
    }

    [Test]
    public async Task CreateContracts_LatestRevit_ImplementsEveryContractOfClient()
    {
        // Arrange
        using var addin = new EmulatedAddin(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);

        // Act
        var windowContracts = addin.CreateWindowContracts();
        var commandContracts = addin.CreateCommandContracts();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(FindMissingContracts(windowContracts)).IsEmpty();
            await Assert.That(FindMissingContracts(commandContracts)).IsEquivalentTo([nameof(AddinContracts.Geometry), nameof(AddinContracts.Updates)]);
        }
    }

    [Test]
    public async Task Dispose_WindowProcess_EndsBeforeQueueOfRevit()
    {
        // Arrange
        var addin = new EmulatedAddin(2027, ModelSize.Empty, TimeProvider.System, NullLoggerFactory.Instance, addWindowProcess: static services => services.AddSingleton<IWindowProcess, DisposableWindow>());
        var queue = addin.Services.GetRequiredService<RevitQueue>();
        var window = (DisposableWindow)addin.Services.GetRequiredService<IWindowProcess>();
        var isQueueOpen = false;
        window.Disposed += (_, _) => isQueueOpen = !queue.RunAsync(["Wall"], CancellationToken.None).IsFaulted;

        // Act
        addin.Dispose();

        // Assert
        await Assert.That(isQueueOpen).IsTrue();
    }

    private static (AddinServer Server, AddinClient Client) Connect(EmulatedAddin addin)
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();

        return (AddinServer.Open(addinStream, addin.CreateWindowContracts(), NullLogger.Instance), AddinClient.Open(clientStream, NullLogger.Instance));
    }

    private static async Task<InspectedObject> DrawWallAsync(AddinClient client, CancellationToken cancellationToken)
    {
        await client.InitializeAsync(cancellationToken);
        var wall = await client.Inspection.OpenAsync(new OpenObjectRequest { Path = Wall }, cancellationToken);
        await client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = wall.ObjectId, Style = new ShapeStyle { Color = "#FF8800", TransparencyPercent = 40 } }, cancellationToken);

        return wall;
    }

    private static IReadOnlyList<string> FindMissingContracts(AddinContracts contracts)
    {
        return [..typeof(AddinContracts).GetProperties().Where(property => property.GetValue(contracts) is null).Select(static property => property.Name)];
    }

    private sealed class DisposableWindow : IWindowProcess, IDisposable
    {
        public event EventHandler? Disposed;

        public Task<bool> StartAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(true);
        }

        public void AllowForeground()
        {
        }

        public void Dispose()
        {
            Disposed?.Invoke(this, EventArgs.Empty);
        }
    }
}
