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
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Backend.Tests.Tree;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend.Tests.Inspection.Documents;

internal sealed class ClosedDocumentTests
{
    [Test]
    [Arguments("Read members")]
    [Arguments("Read paths")]
    [Arguments("Get items")]
    [Arguments("Describe objects")]
    [Arguments("Open path")]
    [Arguments("Find elements")]
    [Arguments("Select objects")]
    [Arguments("Show objects")]
    [Arguments("Get roots")]
    [Arguments("Get groups")]
    [Arguments("Get elements")]
    [Arguments("Get objects of group")]
    [Arguments("Get branches")]
    [Arguments("Find rows")]
    [Arguments("Find path")]
    public async Task Send_DocumentClosedBetweenTimeSlices_ThrowsDocumentClosed(string request, CancellationToken cancellationToken)
    {
        var timeSliceCount = 0;

        while (true)
        {
            // Arrange
            using var client = new TreeClient();
            var response = await SendAsync(client, request, cancellationToken);

            for (var timeSlice = 0; timeSlice <= timeSliceCount; timeSlice++)
            {
                client.Connection.RevitThread.RunIdle();
            }

            if (!client.Connection.RevitThread.HasPostedAction)
            {
                break;
            }

            // Act
            client.Connection.Model.CloseDocument(client.Document);
            client.Connection.RevitThread.RunAll();
            timeSliceCount++;

            // Assert
            var exception = await Assert.That(async () => await response).Throws<ContractException>().Because($"the document closed after the time slice {timeSliceCount}");
            await Assert.That(exception!.Error).IsEqualTo(new DocumentClosedError());
        }

        await Assert.That(timeSliceCount).IsGreaterThan(0).Because("a request of one time slice doesn't test the rule");
    }

    /// <summary>
    ///     Sends a request whose steps run in separate time slices.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous preparation.
    ///     The task result contains the task of the request.
    /// </returns>
    private static async Task<Task> SendAsync(TreeClient client, string request, CancellationToken cancellationToken)
    {
        SampleBuilding.AddTo(client.Document);
        client.Document.Add(new SampleWallType { Id = 103, Layers = { new SampleLayer("Brick", 0.4), new SampleLayer("Air", 0.1), new SampleLayer("Concrete", 0.6) } });
        client.Connection.Model.Activate(client.Document);
        SampleBuilding.AddTo(client.Connection.Model.OpenDocument("d:2"));

        // The selection of other objects starts one more request, which hides the end of the tested one
        client.Connection.Selection.Change(client.Document, 201, 301);

        var wall = await client.Connection.OpenAsync("201", cancellationToken);
        var door = await client.Connection.OpenAsync("301", cancellationToken);
        var layers = await client.Connection.OpenAsync("103.Layers", cancellationToken);
        var roots = await client.GetRootsAsync(TreeGrouping.Category, cancellationToken);
        var groups = request is "Get elements" or "Get objects of group" ? (await client.GetChildrenAsync(roots[0], cancellationToken)).Rows : [];

        var inspection = client.Connection.Inspection;
        var selection = client.Connection.Services.GetRequiredService<ISelection>();
        string[] objectIds = [wall.ObjectId, door.ObjectId];

        client.Connection.TimeProvider.AutoAdvanceAmount = TimeSpan.FromMilliseconds(50);

        return request switch
        {
            "Read members" => inspection.ReadMembersAsync(InspectionClient.CreateReadRequest(objectIds), cancellationToken),
            "Read paths" => inspection.ReadMembersAsync(InspectionClient.CreateReadRequest([layers.ObjectId], ["[0].Name", "[1].Width"]), cancellationToken),
            "Get items" => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = layers.ObjectId }, cancellationToken),
            "Describe objects" => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = objectIds }, cancellationToken),
            "Open path" => inspection.OpenAsync(new OpenObjectRequest { Path = "103.Layers[0].Name" }, cancellationToken),
            "Find elements" => client.Connection.Services.GetRequiredService<ISearch>().FindAsync(new FindElementsRequest { Conditions = [], Skip = 0, Take = 100 }, cancellationToken),
            "Select objects" => selection.SelectAsync(new SelectObjectsRequest { ObjectIds = objectIds }, cancellationToken),
            "Show objects" => selection.ShowAsync(new ShowObjectsRequest { ObjectIds = objectIds }, cancellationToken),
            "Get roots" => client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken),
            "Get groups" => client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = roots[0].RowId, Skip = 0, Take = 100 }, cancellationToken),
            "Get elements" => client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = groups[^1].RowId, Skip = 0, Take = 100 }, cancellationToken),
            "Get objects of group" => client.Tree.GetObjectsAsync(new GetObjectsRequest { RowId = groups[^1].RowId }, cancellationToken),
            "Get branches" => client.Tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = objectIds, Grouping = TreeGrouping.Category }, cancellationToken),
            "Find rows" => client.Tree.FindAsync(new FindRowsRequest { Text = "Brick", Skip = 0, Take = 100 }, cancellationToken),
            "Find path" => client.Tree.FindAsync(new FindRowsRequest { Text = "103.Layers[0].Name", Skip = 0, Take = 100 }, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(request), request, "The test has no such request.")
        };
    }
}
