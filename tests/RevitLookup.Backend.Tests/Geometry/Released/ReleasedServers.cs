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

using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Backend.Tests.Geometry.Released;

/// <summary>
///     Contains the methods of the visualization servers of RevitLookup 2027.0.4 that fill the buffers.
/// </summary>
/// <remarks>The buffers of a part have the order in which the server draws them.</remarks>
internal static class ReleasedServers
{
    private static readonly XYZ[] Normals = [XYZ.BasisX, XYZ.BasisY, XYZ.BasisZ];

    public static Dictionary<ShapePart, RenderingBufferStorage[]> MapBoundingBox(BoundingBoxXYZ box)
    {
        var surfaceBuffer = new RenderingBufferStorage();
        var edgeBuffer = new RenderingBufferStorage();
        var axisBuffers = CreateBuffers(6);

        RenderHelper.MapBoundingBoxSurfaceBuffer(surfaceBuffer, box);
        RenderHelper.MapBoundingBoxEdgeBuffer(edgeBuffer, box);

        var unitVector = new XYZ(1, 1, 1);
        var minPoint = box.Transform.OfPoint(box.Min);
        var maxPoint = box.Transform.OfPoint(box.Max);
        var axisLength = RenderGeometryHelper.InterpolateAxisLengthByPoints(minPoint, maxPoint);

        for (var i = 0; i < Normals.Length; i++)
        {
            var normal = Normals[i];
            var minBuffer = axisBuffers[i];
            var maxBuffer = axisBuffers[i + Normals.Length];

            RenderHelper.MapNormalVectorBuffer(minBuffer, minPoint - unitVector * RevitApiContext.Application.ShortCurveTolerance, normal, axisLength);
            RenderHelper.MapNormalVectorBuffer(maxBuffer, maxPoint + unitVector * RevitApiContext.Application.ShortCurveTolerance, -normal, axisLength);
        }

        return new Dictionary<ShapePart, RenderingBufferStorage[]> { [ShapePart.Surface] = [surfaceBuffer], [ShapePart.Edges] = [edgeBuffer], [ShapePart.Axes] = axisBuffers };
    }

    public static Dictionary<ShapePart, RenderingBufferStorage[]> MapFace(Mesh mesh, double area, XYZ center, XYZ normal, double extrusion)
    {
        var surfaceBuffer = new RenderingBufferStorage();
        var meshGridBuffer = new RenderingBufferStorage();
        var normalBuffer = new RenderingBufferStorage();

        var offset = RenderGeometryHelper.InterpolateOffsetByArea(area);
        var normalLength = RenderGeometryHelper.InterpolateAxisLengthByArea(area);

        RenderHelper.MapSurfaceBuffer(surfaceBuffer, mesh, extrusion);
        RenderHelper.MapMeshGridBuffer(meshGridBuffer, mesh, extrusion);
        RenderHelper.MapNormalVectorBuffer(normalBuffer, center + normal * (offset + extrusion), normal, normalLength);

        return new Dictionary<ShapePart, RenderingBufferStorage[]> { [ShapePart.Surface] = [surfaceBuffer], [ShapePart.Mesh] = [meshGridBuffer], [ShapePart.Normals] = [normalBuffer] };
    }

    public static Dictionary<ShapePart, RenderingBufferStorage[]> MapMesh(Mesh mesh, double extrusion)
    {
        var surfaceBuffer = new RenderingBufferStorage();
        var meshGridBuffer = new RenderingBufferStorage();

        RenderHelper.MapSurfaceBuffer(surfaceBuffer, mesh, extrusion);
        RenderHelper.MapMeshGridBuffer(meshGridBuffer, mesh, extrusion);

        return new Dictionary<ShapePart, RenderingBufferStorage[]> { [ShapePart.Surface] = [surfaceBuffer], [ShapePart.Mesh] = [meshGridBuffer], [ShapePart.Normals] = MapNormals(mesh, extrusion) };
    }

    public static Dictionary<ShapePart, RenderingBufferStorage[]> MapSolid(Solid solid, double scale)
    {
        var scaledSolid = RenderGeometryHelper.ScaleSolid(solid, scale);
        var faceBuffers = CreateBuffers(solid.Faces.Count);
        var edgeBuffers = CreateBuffers(solid.Edges.Count);

        for (var i = 0; i < faceBuffers.Length; i++)
        {
            RenderHelper.MapSurfaceBuffer(faceBuffers[i], scaledSolid.Faces[i], 0);
        }

        for (var i = 0; i < edgeBuffers.Length; i++)
        {
            RenderHelper.MapCurveBuffer(edgeBuffers[i], scaledSolid.Edges[i]);
        }

        return new Dictionary<ShapePart, RenderingBufferStorage[]> { [ShapePart.Surface] = faceBuffers, [ShapePart.Edges] = edgeBuffers };
    }

    public static Dictionary<ShapePart, RenderingBufferStorage[]> MapPolyline(IList<XYZ> vertices, double diameter)
    {
        var surfaceBuffer = new RenderingBufferStorage();
        var curveBuffer = new RenderingBufferStorage();

        RenderHelper.MapCurveSurfaceBuffer(surfaceBuffer, vertices, diameter);
        RenderHelper.MapCurveBuffer(curveBuffer, vertices, diameter);

        return new Dictionary<ShapePart, RenderingBufferStorage[]> { [ShapePart.Surface] = [surfaceBuffer], [ShapePart.Curve] = [curveBuffer], [ShapePart.Direction] = MapDirections(vertices, diameter) };
    }

    public static (RenderingBufferStorage[] Planes, RenderingBufferStorage[] Axes) MapPoint(XYZ point, double axisLength)
    {
        var planeBuffers = CreateBuffers(3);
        var axisBuffers = CreateBuffers(3);
        var normalExtendLength = axisLength > 1 ? 0.8 : axisLength * 0.8;

        for (var i = 0; i < Normals.Length; i++)
        {
            var normal = Normals[i];
            RenderHelper.MapNormalVectorBuffer(axisBuffers[i], point - normal * (axisLength + normalExtendLength), normal, 2 * (axisLength + normalExtendLength));
            RenderHelper.MapSideBuffer(planeBuffers[i], point - normal * axisLength, point + normal * axisLength);
        }

        return (planeBuffers, axisBuffers);
    }

    public static List<XYZ> CollectVertices(IEnumerable<IList<XYZ>> curves, bool isOpen)
    {
        var vertices = new List<XYZ>();
        foreach (var curve in curves)
        {
            foreach (var vertex in curve)
            {
                if (!vertices.Exists(point => point.IsAlmostEqualTo(vertex)))
                {
                    vertices.Add(vertex);
                }
            }
        }

        if (!isOpen)
        {
            vertices.Add(vertices[0]);
        }

        return vertices;
    }

    private static RenderingBufferStorage[] MapNormals(Mesh mesh, double extrusion)
    {
        var buffers = CreateBuffers(mesh.Vertices.Count);
        var area = RenderGeometryHelper.ComputeMeshSurfaceArea(mesh);
        var offset = RenderGeometryHelper.InterpolateOffsetByArea(area);
        var normalLength = RenderGeometryHelper.InterpolateAxisLengthByArea(area);

        var normals = RenderGeometryHelper.GetMeshVertexNormals(mesh);
        for (var i = 0; i < mesh.Vertices.Count; i++)
        {
            RenderHelper.MapNormalVectorBuffer(buffers[i], mesh.Vertices[i] + normals[i] * (offset + extrusion), normals[i], normalLength);
        }

        return buffers;
    }

    private static RenderingBufferStorage[] MapDirections(IList<XYZ> vertices, double diameter)
    {
        var buffers = CreateBuffers(vertices.Count - 1);
        var verticalOffset = 0d;

        for (var i = 0; i < vertices.Count - 1; i++)
        {
            var startPoint = vertices[i];
            var endPoint = vertices[i + 1];
            var centerPoint = (startPoint + endPoint) / 2;

            var segmentVector = endPoint - startPoint;
            var segmentLength = segmentVector.GetLength();
            var segmentDirection = segmentVector.Normalize();
            if (verticalOffset == 0)
            {
                verticalOffset = RenderGeometryHelper.InterpolateOffsetByDiameter(diameter) + diameter / 2d;
            }

            var offsetVector = XYZ.BasisX.CrossProduct(segmentDirection).Normalize() * verticalOffset;
            if (offsetVector.IsZeroLength())
            {
                offsetVector = XYZ.BasisY.CrossProduct(segmentDirection).Normalize() * verticalOffset;
            }

            if (offsetVector.Z < 0)
            {
                offsetVector = -offsetVector;
            }

            var arrowLength = segmentLength > 1 ? 1d : segmentLength * 0.6;
            var arrowOrigin = centerPoint + offsetVector - segmentDirection * (arrowLength / 2);

            RenderHelper.MapNormalVectorBuffer(buffers[i], arrowOrigin, segmentDirection, arrowLength);
        }

        return buffers;
    }

    private static RenderingBufferStorage[] CreateBuffers(int count)
    {
        return [..Enumerable.Range(0, count).Select(static _ => new RenderingBufferStorage())];
    }
}
