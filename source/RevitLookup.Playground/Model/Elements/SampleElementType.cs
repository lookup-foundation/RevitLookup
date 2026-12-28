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
using RevitLookup.Playground.Model.Building;
using RevitLookup.Playground.Model.Geometry;
using RevitLookup.Playground.Model.Units;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Represents a type of the elements in a category.
/// </summary>
/// <param name="document">The document that contains the type.</param>
/// <param name="category">The category of the type.</param>
/// <param name="index">The index of the type in the category.</param>
/// <param name="id">The ID of the type.</param>
/// <param name="name">The name of the type.</param>
internal sealed class SampleElementType(SampleDocument document, SampleCategory category, int index, long id, string name) : SampleElement(document, category, index, id, category.TypeClass, name)
{
    /// <inheritdoc />
    public override string Title => Name;

    /// <inheritdoc />
    public override PreviewKind? PreviewKind => WallStructure.GetLayers(Name).Count > 0 ? Contracts.Inspection.Previews.PreviewKind.CompoundStructure : null;

    /// <inheritdoc />
    public override LevelLayout? Level => null;

    /// <inheritdoc />
    public override SampleElement? ElementType => null;

    /// <inheritdoc />
    public override ObjectPreview? CreatePreview(ProjectUnits units)
    {
        return PreviewKind is null ? null : WallStructure.CreatePreview(Document, Name, units);
    }

    /// <inheritdoc />
    public override IEnumerable<SampleElement> GetDependents()
    {
        return Document.GetElements(Category.Name).Where(element => Category.GetTypeIndex(element.Index) == Index);
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        var layers = WallStructure.GetLayers(Name);

        return memberName switch
        {
            "FamilyName" => Category.Name == "Walls" ? WallStructure.GetFamilyName(Name) : Name.Split(' ')[0],
            "Kind" => Enumeration(layers.Count > 0 ? "Basic" : "Curtain"),
            "Function" => Enumeration(Name.Split(' ')[0] switch
            {
                "Interior" => "Interior",
                "Foundation" => "Foundation",
                "Retaining" => "Retaining",
                _ => "Exterior"
            }),
            "Width" when Category.Name == "Walls" => WallStructure.GetWidth(Name) / SampleGeometry.MillimetersInFoot,
            "GetCompoundStructure" => layers.Count > 0 ? WallStructure.CreateObject(Document, Name) : NullObject,
            "GetSimilarTypes" => Collection(Document.GetElementTypes(Category.Name)),
            "GetDependentElements" => Collection([this]),
            "GetPreviewImage" => Image("System.Drawing.Bitmap", 128, 128),
            _ => base.GetValue(memberName)
        };
    }
}
