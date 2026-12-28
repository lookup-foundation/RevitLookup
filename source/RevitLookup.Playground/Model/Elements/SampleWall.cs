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

using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Playground.Model.Geometry;
using RevitLookup.Playground.Model.Units;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Represents a wall.
/// </summary>
/// <param name="document">The document that contains the wall.</param>
/// <param name="category">The category of the walls.</param>
/// <param name="index">The index of the wall.</param>
/// <param name="id">The ID of the wall.</param>
internal sealed class SampleWall(SampleDocument document, SampleCategory category, int index, long id) : SampleElement(document, category, index, id, category.ElementClass)
{
    private const int StructuralWidthMillimeters = 300;

    /// <summary>
    ///     Gets a value indicating whether the wall is a part of the facade.
    /// </summary>
    public bool IsExterior => !Name.StartsWith("Interior", StringComparison.Ordinal);

    /// <summary>
    ///     Gets a value indicating whether the wall is a part of the structure.
    /// </summary>
    public bool IsStructural => WidthMillimeters >= StructuralWidthMillimeters;

    /// <summary>
    ///     Gets the length of the center line.
    /// </summary>
    public double LengthMillimeters => Geometry!.Axis!.Length * 1000;

    /// <summary>
    ///     Gets the height of the wall.
    /// </summary>
    public double HeightMillimeters => Geometry!.Box.Size.Z * 1000;

    /// <summary>
    ///     Gets the thickness of the wall.
    /// </summary>
    public double WidthMillimeters => WallStructure.GetWidth(Name);

    /// <inheritdoc />
    public override PreviewKind? PreviewKind => WallStructure.GetLayers(Name).Count > 0 ? Contracts.Inspection.Previews.PreviewKind.CompoundStructure : base.PreviewKind;

    /// <inheritdoc />
    public override ObjectPreview? CreatePreview(ProjectUnits units)
    {
        return PreviewKind is Contracts.Inspection.Previews.PreviewKind.CompoundStructure ? WallStructure.CreatePreview(Document, Name, units) : null;
    }

    /// <inheritdoc />
    public override IEnumerable<SampleElement> GetDependents()
    {
        return Document.GetOpenings(this);
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "WallType" => ElementType is { } elementType ? elementType : NullObject,
            "Width" => WidthMillimeters / SampleGeometry.MillimetersInFoot,
            "Orientation" => (Index % 4) switch
            {
                0 => Vector(0, -1, 0),
                1 => Vector(1, 0, 0),
                2 => Vector(0, 1, 0),
                _ => Vector(-1, 0, 0)
            },
            "Flipped" => Index % 11 == 0,
            "StructuralUsage" => Enumeration(IsStructural ? "Bearing" : "NonBearing"),
            "CrossSection" => Enumeration("Vertical"),
            "CurtainGrid" => WidthMillimeters > 0 ? NullObject : new SampleObject("Autodesk.Revit.DB.CurtainGrid", "CurtainGrid"),
            "IsStackedWall" or "IsStackedWallMember" => false,
            "CanHaveProfileSketch" => true,
            "IsWallCrossSectionValid" => Variants("System.Boolean", ("SingleSlanted", "true"), ("Vertical", "true"), ("Tapered", "false")),
            "IsJoinAllowedAtEnd" => Variants("System.Boolean", ("Start", "true"), ("End", Index % 17 == 5 ? "false" : "true")),
            "FindInserts" => Collection(GetDependents().ToArray()),
            "GetSideFaces" => CreateSideFaces(),
            "GetBottomFaces" or "GetTopFaces" => new SampleFailure("Autodesk.Revit.Exceptions.ArgumentException", "The host object is not a roof, a floor, or a ceiling."),
            _ => base.GetValue(memberName)
        };
    }

    /// <inheritdoc />
    protected override IReadOnlyCollection<SampleElement> GetMaterials()
    {
        var names = WallStructure.GetLayers(Name).Select(static layer => layer.Material).ToHashSet();

        return Document.GetElements("Materials").Where(material => names.Contains(material.Name)).ToArray();
    }

    private SampleCollection CreateSideFaces()
    {
        var faces = Geometry!.Solid!.SideFaces;

        return new SampleCollection(2, () => [SampleGeometry.CreateFace(faces[0]), SampleGeometry.CreateFace(faces[2])]) { Unit = "variants" };
    }
}
