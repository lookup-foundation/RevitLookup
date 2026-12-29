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

namespace RevitLookup.Playground.Revit.Model.Geometry;

/// <summary>
///     Represents a flat or a cylindrical face of a solid.
/// </summary>
internal sealed record SolidFace
{
    /// <summary>
    ///     Gets or initializes the side of the solid.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the area in square meters.
    /// </summary>
    public required double Area { get; init; }

    /// <summary>
    ///     Gets or initializes the direction of the first axis.
    /// </summary>
    public required SpacePoint XVector { get; init; }

    /// <summary>
    ///     Gets or initializes the direction of the second axis.
    /// </summary>
    public required SpacePoint YVector { get; init; }

    /// <summary>
    ///     Gets or initializes the loop around the face and the loops around its openings.
    /// </summary>
    public required IReadOnlyList<IReadOnlyList<SpaceCurve>> Loops { get; init; }

    /// <summary>
    ///     Gets or initializes the three points of each triangle in a drawing of the face.
    /// </summary>
    public required IReadOnlyList<SpacePoint> Triangles { get; init; }

    /// <summary>
    ///     Gets or initializes the three points of each triangle in the mesh of the face.
    /// </summary>
    public required IReadOnlyList<SpacePoint> MeshTriangles { get; init; }

    /// <summary>
    ///     Gets or initializes the circle of a cylindrical face, or <see langword="null" /> for a flat face.
    /// </summary>
    public SpaceCircle? Circle { get; init; }

    /// <summary>
    ///     Gets the direction from the solid at the start of the first loop.
    /// </summary>
    public SpacePoint Normal => XVector.Cross(YVector);
}
