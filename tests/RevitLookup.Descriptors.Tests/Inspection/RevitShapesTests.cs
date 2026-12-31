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
using RevitLookup.Contracts.Geometry;
using RevitLookup.Descriptors.Previews;
using RevitLookup.Inspection.Previews;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class RevitShapesTests : DocumentTest
{
    private const double Tolerance = 1e-9;

    [Test]
    public async Task Convert_RotatedBox_ReturnsCornersInModel()
    {
        // Arrange
        var box = new BoundingBoxXYZ { Min = XYZ.Zero, Max = new XYZ(1, 2, 3), Transform = Transform.CreateRotation(XYZ.BasisZ, Math.PI) };

        // Act
        var model = RevitShapes.Convert(box);

        // Assert
        await Assert.That(new XYZ(model.Max.X, model.Max.Y, model.Max.Z).IsAlmostEqualTo(new XYZ(-1, -2, 3))).IsTrue();
    }

    [Test]
    public async Task Convert_Wall_ReturnsBoxAroundIt()
    {
        // Arrange
        var wall = CreateWall();
        var box = wall.get_BoundingBox(null);

        // Act
        var model = RevitShapes.Convert(box);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(model.Min).IsEqualTo(new ModelVector(box.Min.X, box.Min.Y, box.Min.Z));
            await Assert.That(model.Max).IsEqualTo(new ModelVector(box.Max.X, box.Max.Y, box.Max.Z));
        }
    }

    [Test]
    public async Task Convert_Solid_ReturnsTrianglesAndEdges()
    {
        // Act
        var model = (SolidModel)RevitShapes.Convert(new ShapeSource(CreateCube()))!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(model.Faces).Count().IsEqualTo(6);
            await Assert.That(model.Faces.Sum(static face => face.TriangleCount)).IsEqualTo(12);
            await Assert.That(model.Edges).Count().IsEqualTo(12);
            await Assert.That(model.Size).IsEqualTo(1).Within(Tolerance);
        }
    }

    [Test]
    public async Task Convert_Face_ReturnsNormalPerVertex()
    {
        // Arrange
        var face = CreateCube().Faces.Cast<PlanarFace>().Single(static face => face.FaceNormal.Z > 0);

        // Act
        var model = (FaceModel)RevitShapes.Convert(new ShapeSource(face))!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(model.VertexNormals).Count().IsEqualTo(model.Mesh.Vertices.Length);
            await Assert.That(model.VertexNormals.All(static normal => (normal - ModelVector.BasisZ).IsZero)).IsTrue();
            await Assert.That((model.Center - new ModelVector(0.5, 0.5, 1)).IsZero).IsTrue();
            await Assert.That(model.Area).IsEqualTo(1).Within(Tolerance);
        }
    }

    [Test]
    public async Task Convert_CurveLoop_ReturnsClosedChain()
    {
        // Act
        var model = (CurveModel)RevitShapes.Convert(new ShapeSource(CreateSquare()))!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(model.Kind).IsEqualTo(ShapeKind.CurveLoop);
            await Assert.That(model.Points).Count().IsEqualTo(5);
            await Assert.That(model.Points[^1]).IsEqualTo(model.Points[0]);
        }
    }

    private static CurveLoop CreateSquare()
    {
        XYZ[] corners = [XYZ.Zero, new XYZ(1, 0, 0), new XYZ(1, 1, 0), new XYZ(0, 1, 0)];

        return CurveLoop.Create([..corners.Select((corner, index) => (Curve)Line.CreateBound(corner, corners[(index + 1) % corners.Length]))]);
    }

    private static Solid CreateCube()
    {
        return GeometryCreationUtilities.CreateExtrusionGeometry([CreateSquare()], XYZ.BasisZ, 1);
    }
}
