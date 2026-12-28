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

using Avalonia;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Converts the points of the model to the places of an axonometric drawing.
/// </summary>
/// <param name="Scale">The length of an axis of the model with the length 1.</param>
/// <param name="Origin">The place of the origin of the model.</param>
internal readonly record struct ShapeProjection(double Scale, Point Origin)
{
    /// <summary>
    ///     Gets the projection with the scale of the model.
    /// </summary>
    public static ShapeProjection Unit { get; } = new(1, default);

    /// <summary>
    ///     Converts a point.
    /// </summary>
    /// <param name="point">The point of the model.</param>
    /// <returns>The place with its depth. A nearer place has a greater depth.</returns>
    /// <remarks>The three axes of the model have equal lengths in the drawing. The depth has the same scale as a vector that is perpendicular to the direction to the viewer.</remarks>
    public Vector3D Project(Vector3D point)
    {
        var horizontal = (point.X + point.Y) * Math.Cos(Math.PI / 6);
        var vertical = (point.X - point.Y) * Math.Sin(Math.PI / 6) - point.Z;
        var depth = (point.X - point.Y + point.Z) * Math.Sqrt(0.5);

        return new Vector3D(Origin.X + horizontal * Scale, Origin.Y + vertical * Scale, depth * Scale);
    }

    /// <summary>
    ///     Converts the points of a line.
    /// </summary>
    /// <param name="line">The points of the model.</param>
    /// <returns>The places with their depths.</returns>
    public Vector3D[] ProjectLine(Vector3D[] line)
    {
        return Array.ConvertAll(line, Project);
    }
}
