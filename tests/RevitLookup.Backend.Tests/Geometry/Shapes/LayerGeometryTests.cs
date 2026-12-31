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

using RevitLookup.Backend.Geometry.Shapes;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Geometry.Shapes;

internal sealed class LayerGeometryTests
{
    private const int TrianglePointCount = 3;
    private const int LinePointCount = 2;

    [Test]
    public async Task Split_LargestGeometryOfOneBuffer_ReturnsSameGeometry()
    {
        // Arrange
        var geometry = CreateSeparateLines(LayerGeometry.MaxVertexCount / LinePointCount);

        // Act
        var geometries = geometry.Split(LinePointCount);

        // Assert
        await Assert.That(geometries).IsEquivalentTo([geometry]).Because("a copy of the vertices takes time");
    }

    [Test]
    public async Task Split_OneLineAboveLimit_FillsFirstBuffer()
    {
        // Arrange
        var geometry = CreateSeparateLines(LayerGeometry.MaxVertexCount / LinePointCount + 1);

        // Act
        var geometries = geometry.Split(LinePointCount);

        // Assert
        await Assert.That(geometries.Select(static item => item.Vertices.Length)).IsEquivalentTo([LayerGeometry.MaxVertexCount, LinePointCount], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(TrianglePointCount)]
    [Arguments(LinePointCount)]
    public async Task Split_LargeGrid_ContainsSamePrimitives(int primitiveSize)
    {
        // Arrange
        var geometry = CreateGrid(sideCount: 400, primitiveSize);

        // Act
        var geometries = geometry.Split(primitiveSize).ToArray();

        // Assert
        var points = geometries.SelectMany(static item => item.Indices.Select(index => item.Vertices[index]));

        using (Assert.Multiple())
        {
            await Assert.That(geometries.Length).IsGreaterThan(1);
            await Assert.That(geometries.Max(static item => item.Vertices.Length)).IsLessThanOrEqualTo(LayerGeometry.MaxVertexCount);
            await Assert.That(geometries.All(item => item.Indices.Length % primitiveSize == 0)).IsTrue().Because("a buffer contains only complete triangles or lines");
            await Assert.That(points.SequenceEqual(geometry.Indices.Select(index => geometry.Vertices[index]))).IsTrue().Because("the view shows the same triangles or lines");
        }
    }

    private static LayerGeometry CreateSeparateLines(int count)
    {
        return new LayerGeometry([..Enumerable.Range(0, count * LinePointCount).Select(static index => new ModelVector(index, 0, 0))], [..Enumerable.Range(0, count * LinePointCount)]);
    }

    private static LayerGeometry CreateGrid(int sideCount, int primitiveSize)
    {
        var rowLength = sideCount + 1;
        var vertices = Enumerable.Range(0, rowLength * rowLength).Select(index => (Row: index / rowLength, Column: index % rowLength)).Select(static cell => new ModelVector(cell.Column, cell.Row, 0));
        var corners = Enumerable.Range(0, rowLength * rowLength).Where(index => index % rowLength < sideCount && index / rowLength < sideCount);
        var indices = corners.SelectMany(corner => new[] { corner, corner + 1, corner + rowLength }.Take(primitiveSize));

        return new LayerGeometry([..vertices], [..indices]);
    }
}
