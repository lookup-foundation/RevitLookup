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
///     Determines the geometry of a shape.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<ShapeKind>))]
public enum ShapeKind
{
    /// <summary>
    ///     A geometry of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     A box, or the box around an element.
    /// </summary>
    BoundingBox,

    /// <summary>
    ///     A face of a solid.
    /// </summary>
    Face,

    /// <summary>
    ///     A mesh of triangles.
    /// </summary>
    Mesh,

    /// <summary>
    ///     A solid.
    /// </summary>
    Solid,

    /// <summary>
    ///     A curve or an edge of a solid.
    /// </summary>
    Curve,

    /// <summary>
    ///     A chain of curves.
    /// </summary>
    CurveLoop,

    /// <summary>
    ///     A point.
    /// </summary>
    Point
}
