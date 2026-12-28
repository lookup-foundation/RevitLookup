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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Playground.Model.Geometry;
using RevitLookup.Playground.Model.Units;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Defines the layers of the wall types.
/// </summary>
internal static class WallStructure
{
    private static readonly WallLayer GypsumFinish = new("Finish2", "Gypsum Wall Board", "#E4E2DC", 16);

    /// <summary>
    ///     Finds the layers of a wall type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The layers from the exterior side, or an empty list if the type has none.</returns>
    public static IReadOnlyList<WallLayer> GetLayers(string typeName)
    {
        return typeName switch
        {
            "Exterior - Brick on CMU" => [new WallLayer("Finish1", "Brick, Common", "#AA5C46", 90), new WallLayer("Insulation", "Rigid Insulation", "#ECC878", 75), new WallLayer("Structure", "Concrete Masonry Units", "#979792", 190), GypsumFinish],
            "Interior - Partition" => [GypsumFinish, new WallLayer("Structure", "Metal Stud Layer", "#7E8A94", 92), GypsumFinish],
            "Interior - Blockwork 140" => [GypsumFinish, new WallLayer("Structure", "Concrete Masonry Units", "#979792", 140), GypsumFinish],
            "Foundation - 300mm Concrete" or "Retaining - 300mm Concrete" => [new WallLayer("Structure", "Concrete, Cast-in-Place", "#B2B0AA", 300)],
            _ => []
        };
    }

    /// <summary>
    ///     Computes the thickness of a wall type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The thickness in millimeters.</returns>
    public static double GetWidth(string typeName)
    {
        return GetLayers(typeName).Sum(static layer => layer.WidthMillimeters);
    }

    /// <summary>
    ///     Finds the family of a wall type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The name of the system family.</returns>
    public static string GetFamilyName(string typeName)
    {
        return GetLayers(typeName).Count > 0 ? "Basic Wall" : "Curtain Wall";
    }

    /// <summary>
    ///     Creates the drawing of the layers.
    /// </summary>
    /// <param name="document">The document with the materials.</param>
    /// <param name="typeName">The name of the type.</param>
    /// <param name="units">The units of the quantities.</param>
    /// <returns>The data of the drawing.</returns>
    public static CompoundStructurePreview CreatePreview(SampleDocument document, string typeName, ProjectUnits units)
    {
        return new CompoundStructurePreview
        {
            Layers = GetLayers(typeName).Select(layer => new CompoundStructureLayer
            {
                Function = layer.Function,
                Material = layer.Material,
                MaterialElement = FindMaterial(document, layer) is { } material ? new ElementReference { DocumentId = document.Id, ElementId = material.Id } : null,
                Color = layer.Color,
                WidthMillimeters = layer.WidthMillimeters,
                Width = units.Convert(SampleQuantity.FromMillimeters(layer.WidthMillimeters))
            }).ToArray(),
            Width = units.Convert(SampleQuantity.FromMillimeters(GetWidth(typeName)))
        };
    }

    /// <summary>
    ///     Creates the object that contains the layers.
    /// </summary>
    /// <param name="document">The document with the materials.</param>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateObject(SampleDocument document, string typeName)
    {
        var layers = GetLayers(typeName);

        return new SampleObject("Autodesk.Revit.DB.CompoundStructure", "CompoundStructure")
        {
            Description = $"{layers.Count} layers",
            Values = memberName => memberName switch
            {
                "LayerCount" => layers.Count,
                "GetWidth" => GetWidth(typeName) / SampleGeometry.MillimetersInFoot,
                "GetLayers" => new SampleCollection(layers.Count, () => layers.Select((layer, index) => CreateLayer(document, layer, index))),
                _ => null
            }
        };
    }

    private static SampleObject CreateLayer(SampleDocument document, WallLayer layer, int index)
    {
        return new SampleObject("Autodesk.Revit.DB.CompoundStructureLayer", layer.Function)
        {
            Description = layer.Material,
            Values = memberName => memberName switch
            {
                "Function" => Enumeration(layer.Function),
                "Width" => layer.WidthMillimeters / SampleGeometry.MillimetersInFoot,
                "LayerId" => index,
                "MaterialId" => FindMaterial(document, layer) is { } material ? material : InvalidElementId,
                _ => null
            }
        };
    }

    private static SampleElement? FindMaterial(SampleDocument document, WallLayer layer)
    {
        return document.GetElements("Materials").FirstOrDefault(material => material.Name == layer.Material);
    }
}
