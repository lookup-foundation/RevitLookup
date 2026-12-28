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

using System.Threading.Channels;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Playground.Tests.Geometry;

internal sealed class EmulatedGeometryTests
{
    private static readonly ShapeStyle Style = new() { Color = "#FF8800", TransparencyPercent = 40 };

    [Test]
    public async Task Draw_SameObject_ReturnsSameShape(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync("875211", cancellationToken);
        var states = ObserveStates(connection);

        // Act
        var firstShape = await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = wall.ObjectId, Style = Style }, cancellationToken);
        var secondShape = await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = wall.ObjectId, Style = Style }, cancellationToken);
        await connection.Client.Geometry.HideAsync(new HideShapesRequest { ShapeIds = [firstShape.ShapeId] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(secondShape).IsEqualTo(firstShape);
            await Assert.That((await states.ReadAsync(cancellationToken)).Shapes).IsEquivalentTo([new DrawnShape { ShapeId = firstShape.ShapeId, ObjectId = wall.ObjectId }]);
            await Assert.That((await states.ReadAsync(cancellationToken)).Shapes).IsEmpty();
        }
    }

    [Test]
    public async Task Delete_DrawnElement_RemovesShape(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync("875211", cancellationToken);
        var face = await connection.OpenAsync("875211.GetSideFaces()[0]", cancellationToken);
        var states = ObserveStates(connection);
        await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = face.ObjectId, Style = Style }, cancellationToken);
        await states.ReadAsync(cancellationToken);

        // Act
        await connection.Client.Editing.DeleteAsync(new DeleteElementsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);

        // Assert
        await Assert.That((await states.ReadAsync(cancellationToken)).Shapes).IsEmpty();
    }

    [Test]
    public async Task Draw_ObjectWithoutGeometry_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wallType = await connection.OpenAsync("875211.WallType", cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = wallType.ObjectId, Style = Style }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = wallType.ObjectId });
    }

    private static ChannelReader<GeometryState> ObserveStates(EmulatedConnection connection)
    {
        var states = Channel.CreateUnbounded<GeometryState>();
        connection.Client.Geometry.Changed += (_, state) => states.Writer.TryWrite(state);

        return states.Reader;
    }
}
