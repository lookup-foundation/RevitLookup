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

using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Geometry;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents a geometry that Revit can also draw in its views.
/// </summary>
internal sealed record ShapePicture : Picture
{
    private ShapePicture()
    {
    }

    /// <summary>
    ///     Gets the kind of the geometry.
    /// </summary>
    public required ShapeKind Kind { get; init; }

    /// <summary>
    ///     Gets the identifier of the object that has the geometry.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets the identifier of the document of the object.
    /// </summary>
    public required string DocumentId { get; init; }

    /// <summary>
    ///     Gets the path that opens the object.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    ///     Gets the name of the object.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the geometry in millimeters.
    /// </summary>
    public required Geometry3D Geometry { get; init; }

    /// <summary>
    ///     Creates a <see cref="ShapePicture" /> from the data of an object.
    /// </summary>
    /// <param name="preview">The data.</param>
    /// <param name="inspectedObject">The object.</param>
    /// <returns>The <see cref="ShapePicture" />, or <see langword="null" /> if the data contains nothing to draw.</returns>
    public static ShapePicture? Create(ShapePreview preview, InspectedObject inspectedObject)
    {
        if (preview.CreateGeometry() is not { } geometry)
        {
            return null;
        }

        return new ShapePicture
        {
            Kind = preview.ShapeKind,
            ObjectId = inspectedObject.ObjectId,
            DocumentId = preview.DocumentId,
            Path = preview.Path,
            Name = inspectedObject.Name,
            Geometry = geometry
        };
    }
}
