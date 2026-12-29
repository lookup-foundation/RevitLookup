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

namespace RevitLookup.Backend.Tests.Geometry.Released;

/// <summary>
///     Converts the input of the released version to the input of the tested one.
/// </summary>
internal static class ReleasedShapeExtensions
{
    extension(XYZ point)
    {
        public ModelVector ToModel()
        {
            return new ModelVector(point.X, point.Y, point.Z);
        }
    }

    extension(IEnumerable<XYZ> points)
    {
        public ModelVector[] ToModel()
        {
            return [..points.Select(point => point.ToModel())];
        }
    }

    extension(Mesh mesh)
    {
        public TriangleMesh ToModel()
        {
            return new TriangleMesh(mesh.Vertices.ToModel(), [..Enumerable.Range(0, mesh.NumTriangles * 3).Select(index => (int)mesh.get_Triangle(index / 3).get_Index(index % 3))]);
        }

        public ModelVector[] GetVertexNormals(TriangleMesh triangles)
        {
            return mesh.DistributionOfNormals switch
            {
                DistributionOfNormals.AtEachPoint => [..Enumerable.Range(0, mesh.Vertices.Count).Select(index => mesh.GetNormal(index).ToModel())],
                DistributionOfNormals.OnEachFacet => triangles.CreateVertexNormals([..Enumerable.Range(0, mesh.NumTriangles).Select(index => mesh.GetNormal(index).ToModel())]),
                _ => [..Enumerable.Repeat(mesh.GetNormal(0).ToModel(), mesh.Vertices.Count)]
            };
        }
    }

    extension(Solid solid)
    {
        public SolidModel ToModel()
        {
            var box = solid.GetBoundingBox();
            var size = box.Max - box.Min;

            return new SolidModel(
                [..solid.Faces.Select(face => face.ToModel())],
                [..solid.Edges.Select(edge => edge.ToModel())],
                box.Transform.Origin.ToModel(),
                Math.Max(size.X, Math.Max(size.Y, size.Z)),
                RevitApiContext.Application.VertexTolerance * 3);
        }
    }
}
