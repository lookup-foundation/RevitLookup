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

using Microsoft.Extensions.Logging.Abstractions;
using Nerdbank.Streams;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Pipes;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tree;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Tests;

internal sealed class EmulatedAddinTests
{
    private const string Wall = "875211";

    [Test]
    public async Task Contracts_NamedPipe_ShowSampleModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var addin = new EmulatedAddin(2027, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
        var pipeName = $"RevitLookup.Tests.{Guid.NewGuid():N}";
        await using var serverPipe = PipeServer.Create(pipeName);
        var connection = serverPipe.WaitForConnectionAsync(cancellationToken);
        var clientPipe = await PipeClient.ConnectAsync(pipeName, TimeSpan.FromSeconds(10), cancellationToken);
        await connection;

        using var server = AddinServer.Open(serverPipe, addin.CreateWindowContracts(), NullLogger.Instance);
        using var client = AddinClient.Open(clientPipe, NullLogger.Instance);

        // Act
        var session = await client.InitializeAsync(cancellationToken);
        var roots = await client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken);
        var groups = await client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = roots.Rows[0].RowId, Skip = 0, Take = 100 }, cancellationToken);
        var category = groups.Rows.Single(static row => row.Name == "Walls");
        var wallTypes = await client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = category.RowId, Skip = 0, Take = 1 }, cancellationToken);
        var walls = await client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = wallTypes.Rows[0].RowId, Skip = 0, Take = 1 }, cancellationToken);
        var members = await client.Inspection.ReadMembersAsync(new ReadMembersRequest { ObjectIds = [walls.Rows[0].ObjectId!], MemberPaths = ["Parameters[\"Unconnected Height\"]"], MaxItemCount = 0, MaxTextLength = 100, TimeLimitMilliseconds = 50 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(session.RevitVersion).IsEqualTo("2027");
            await Assert.That(category.Description).IsEqualTo("412");
            await Assert.That(members.Objects[0].Members[0].State).IsEqualTo(MemberState.Evaluated);
            await Assert.That(members.Objects[0].Members[0].Value).IsTypeOf<QuantityValue>();
        }
    }

    [Test]
    public async Task CreateCommandContracts_TwoCommands_HaveSeparateObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var addin = new EmulatedAddin(2027, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
        var firstCommand = addin.CreateCommandContracts();
        var secondCommand = addin.CreateCommandContracts();

        // Act
        var firstWall = await firstCommand.Inspection!.OpenAsync(new OpenObjectRequest { Path = "875211" }, cancellationToken);
        await firstCommand.Inspection.OpenAsync(new OpenObjectRequest { Path = "875218" }, cancellationToken);
        var secondWall = await secondCommand.Inspection!.OpenAsync(new OpenObjectRequest { Path = "875218" }, cancellationToken);

        // Assert
        await Assert.That(secondWall.ObjectId).IsEqualTo(firstWall.ObjectId);
        await Assert.That(secondWall.Path).IsEqualTo("875218");
    }

    [Test]
    public async Task Contracts_SecondConnection_ShowSampleModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var addin = new EmulatedAddin(2027, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
        var windowRequest = new TaskCompletionSource<WindowRequest>(TaskCreationOptions.RunContinuationsAsynchronously);

        var (firstServer, firstClient) = Connect(addin);
        await firstClient.InitializeAsync(cancellationToken);
        var firstWall = await firstClient.Inspection.OpenAsync(new OpenObjectRequest { Path = Wall }, cancellationToken);
        firstClient.Dispose();
        await firstServer.Completion.WaitAsync(cancellationToken);

        // Act
        var (server, client) = Connect(addin);
        client.Session.WindowRequested += (_, request) => windowRequest.TrySetResult(request);
        var session = await client.InitializeAsync(cancellationToken);
        var wall = await client.Inspection.OpenAsync(new OpenObjectRequest { Path = Wall }, cancellationToken);
        await addin.OpenWindowAsync();

        // Assert
        using (server)
        using (client)
        using (Assert.Multiple())
        {
            await Assert.That(session.Documents).Count().IsEqualTo(1);
            await Assert.That(wall.Element).IsEqualTo(firstWall.Element);
            await Assert.That((await windowRequest.Task.WaitAsync(cancellationToken)).ObjectIds).IsEmpty();
        }
    }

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
}
