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
using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Units;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Creates the drawings and the objects of the layers in the wall types and in the floor types.
/// </summary>
internal static class WallStructure
{
    /// <summary>
    ///     Finds the layers of a type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The layers from the exterior side of a wall or from the top of a floor, or an empty list if the type has none.</returns>
    public static IReadOnlyList<ConstructionLayer> GetLayers(string typeName)
    {
        return FindConstruction(typeName)?.Layers ?? [];
    }

    /// <summary>
    ///     Returns the thickness of a type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The thickness in millimeters.</returns>
    public static double GetWidth(string typeName)
    {
        return FindConstruction(typeName)?.WidthMillimeters ?? 0;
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
                "GetWidth" => SampleQuantity.FromMillimeters(GetWidth(typeName)).InternalValue,
                "GetLayers" => new SampleCollection(layers.Count, () => layers.Select((layer, index) => CreateLayer(document, layer, index))),
                _ => CompoundStructureValues.Find(FindConstruction(typeName)!, memberName)
            }
        };
    }

    private static SampleObject CreateLayer(SampleDocument document, ConstructionLayer layer, int index)
    {
        return new SampleObject("Autodesk.Revit.DB.CompoundStructureLayer", layer.Function)
        {
            Description = layer.Material,
            Values = memberName => memberName switch
            {
                "Function" => Enumeration(layer.Function),
                "Width" => SampleQuantity.FromMillimeters(layer.WidthMillimeters).InternalValue,
                "LayerId" => index,
                "MaterialId" => FindMaterial(document, layer) is { } material ? material : InvalidElementId,
                _ => CompoundStructureValues.FindLayerValue(layer, memberName)
            }
        };
    }

    private static SampleElement? FindMaterial(SampleDocument document, ConstructionLayer layer)
    {
        return document.FindMaterial(layer.Material);
    }

    private static Construction? FindConstruction(string typeName)
    {
        return WallConstructions.Find(typeName) ?? FloorConstructions.Find(typeName);
    }
}
