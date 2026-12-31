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

namespace RevitLookup.Backend.Tests.Geometry.Shapes;

internal static class LayerGeometryExtensions
{
    private const int RoundedDigits = 9;

    extension(LayerGeometry geometry)
    {
        public (ModelVector Start, ModelVector End)[] GetLines()
        {
            return [..geometry.Indices.Chunk(2).Select(line => (geometry.Vertices[line[0]].Round(), geometry.Vertices[line[1]].Round()))];
        }

        public (ModelVector Start, ModelVector End)[] GetArrows()
        {
            return [..geometry.GetLines().Chunk(LineBuilder.ArrowLineCount).Select(static lines => lines[0])];
        }

        public double ComputeArea()
        {
            return new TriangleMesh(geometry.Vertices, geometry.Indices).ComputeArea();
        }
    }

    extension(ModelVector vector)
    {
        public ModelVector Round()
        {
            return new ModelVector(Math.Round(vector.X, RoundedDigits), Math.Round(vector.Y, RoundedDigits), Math.Round(vector.Z, RoundedDigits));
        }
    }
}
