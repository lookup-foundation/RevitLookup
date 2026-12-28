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

using System.Text.Json.Serialization;
using RevitLookup.Contracts.Serialization;

namespace RevitLookup.Contracts.Geometry;

/// <summary>
///     Determines a part of a shape that has a separate color.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<ShapePart>))]
public enum ShapePart
{
    /// <summary>
    ///     A part of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     The sides of a box, a face, a mesh, the faces of a solid, or the tube around a curve.
    /// </summary>
    Surface,

    /// <summary>
    ///     The edges of a box or a solid.
    /// </summary>
    Edges,

    /// <summary>
    ///     The triangles of a face or a mesh.
    /// </summary>
    Mesh,

    /// <summary>
    ///     The arrow of the normal in the center of a face, or at each vertex of a mesh.
    /// </summary>
    Normals,

    /// <summary>
    ///     The arrows of the axes at two corners of a box.
    /// </summary>
    Axes,

    /// <summary>
    ///     The lines of a curve or of a chain of curves.
    /// </summary>
    Curve,

    /// <summary>
    ///     The arrows along a curve.
    /// </summary>
    Direction,

    /// <summary>
    ///     The planes through a point.
    /// </summary>
    /// <remarks>Each plane belongs to an axis. It is visible together with the axis and has the color of the axis.</remarks>
    Planes,

    /// <summary>
    ///     The X axis through a point.
    /// </summary>
    XAxis,

    /// <summary>
    ///     The Y axis through a point.
    /// </summary>
    YAxis,

    /// <summary>
    ///     The Z axis through a point.
    /// </summary>
    ZAxis
}
