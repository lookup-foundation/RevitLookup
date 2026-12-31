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

internal sealed class TriangleMeshTests
{
    private static readonly ModelVector[] Corners = [ModelVector.Zero, new(1, 2, 3), new(4, 4, 4), new(3, 2, 1), new(9, 9, 9)];
    private static readonly TriangleMesh Parallelogram = new(Corners, [0, 1, 2, 2, 3, 0]);

    [Test]
    public async Task ComputeArea_TwoTriangles_ReturnsAreaOfBoth()
    {
        // Act
        var area = Parallelogram.ComputeArea();

        // Assert
        await Assert.That(area).IsEqualTo(Math.Sqrt(4 * 4 + 8 * 8 + 4 * 4)).Within(ModelVector.Tolerance);
    }

    [Test]
    public async Task CreateVertexNormals_CommonCorners_HaveNormalOfFirstTriangle()
    {
        // Act
        var normals = Parallelogram.CreateVertexNormals([ModelVector.BasisZ, ModelVector.BasisX]);

        // Assert
        await Assert.That(normals).IsEquivalentTo([ModelVector.BasisZ, ModelVector.BasisZ, ModelVector.BasisZ, ModelVector.BasisX, ModelVector.Zero], CollectionOrdering.Matching);
    }
}
