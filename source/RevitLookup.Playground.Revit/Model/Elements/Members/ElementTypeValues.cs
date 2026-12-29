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

using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Geometry;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members of a type.
/// </summary>
internal static class ElementTypeValues
{
    /// <summary>
    ///     The <see href="https://www.ashrae.org/news/esociety/determining-the-absolute-roughness-of-phenolic-duct">average roughness</see> of a galvanized steel duct in feet.
    /// </summary>
    private const double SteelRoughness = 0.0003;

    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="elementType">The type.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleElementType elementType, string memberName)
    {
        return elementType.Category.Name switch
        {
            "Walls" => FindWallValue(WallConstructions.Find(elementType.Name)!, memberName),
            "Floors" => FindFloorValue(elementType, memberName),
            "Ducts" => FindDuctValue(elementType, memberName),
            _ => FindSymbolValue(elementType, memberName)
        } ?? FindCommonValue(elementType, memberName);
    }

    private static SampleValue? FindCommonValue(SampleElementType elementType, string memberName)
    {
        return memberName switch
        {
            "CanBeCopied" or "CanBeRenamed" => true,
            // The type contains its materials, and the sample of an element adds the ones of the instance
            "GetMaterialArea" or "GetMaterialVolume" => EmptyCollection,
            "ThermalProperties" => WallStructure.GetLayers(elementType.Name).Count > 0 ? new SampleObject("Autodesk.Revit.DB.ThermalProperties", "ThermalProperties") : NullObject,
            _ => null
        };
    }

    private static SampleValue? FindWallValue(Construction construction, string memberName)
    {
        return memberName switch
        {
            "Kind" => Enumeration($"{construction.Kind}"),
            "Function" => Enumeration(construction.Name switch
            {
                _ when construction.Name.StartsWith("Interior - Shaft", StringComparison.Ordinal) => "Coreshaft",
                _ when construction.Name.StartsWith("Interior", StringComparison.Ordinal) => "Interior",
                _ when construction.Name.StartsWith("Foundation", StringComparison.Ordinal) => "Foundation",
                _ when construction.Name.StartsWith("Retaining", StringComparison.Ordinal) => "Retaining",
                _ => "Exterior"
            }),
            "IsWallTypeValidForFaceWall" => construction.Kind is not ConstructionKind.Stacked,
            _ => null
        };
    }

    private static SampleValue? FindFloorValue(SampleElementType floorType, string memberName)
    {
        return memberName switch
        {
            "IsFoundationSlab" => false,
            "StructuralMaterialId" => ElementId(FloorConstructions.Find(floorType.Name)!.Layers is [.., var structure] ? floorType.Document.FindMaterial(structure.Material) : null),
            _ => default(SampleValue?)
        };
    }

    /// <summary>
    ///     The preferences of the routing contain the fittings, and the obsolete members of the type return none.
    /// </summary>
    private static SampleValue? FindDuctValue(SampleElementType ductType, string memberName)
    {
        return memberName switch
        {
            "Shape" => Enumeration(ductType.Name == DuctLayout.RoundType ? "Round" : "Rectangular"),
            "PreferredJunctionType" => Enumeration(ductType.Name.EndsWith("Taps", StringComparison.Ordinal) ? "Tap" : "Tee"),
            "Roughness" => SteelRoughness,
            "RoutingPreferenceManager" => new SampleObject("Autodesk.Revit.DB.RoutingPreferenceManager", "RoutingPreferenceManager"),
            "Cross" or "Elbow" or "MultiShapeTransition" or "Tap" or "Tee" or "Transition" or "Union" => NullObject,
            _ => null
        };
    }

    private static SampleValue? FindSymbolValue(SampleElementType symbol, string memberName)
    {
        var isStructural = symbol.Category.Name.StartsWith("Structural", StringComparison.Ordinal);

        return memberName switch
        {
            // Revit activates a type when a person places its first instance
            "IsActive" => true,
            "Family" => ProjectElement.CreateFamily(symbol),
            "StructuralMaterialType" => Enumeration(FamilyInstanceValues.GetStructuralMaterialType(symbol)),
            "CanHaveStructuralSection" => isStructural,
            "GetStructuralSection" => isStructural ? new SampleObject("Autodesk.Revit.DB.Structure.StructuralSections.StructuralSection", symbol.Name) : NullObject,
            "HasThermalProperties" => symbol.Category.Name is "Doors" or "Windows" or "Curtain Panels",
            "GetThermalProperties" => symbol.Category.Name is "Doors" or "Windows" or "Curtain Panels" ? new SampleObject("Autodesk.Revit.DB.FamilyThermalProperties", "FamilyThermalProperties") : NullObject,
            "GetFamilyPointLocations" => EmptyCollection,
            "Origin" => SampleGeometry.CreatePoint(new SpacePoint(0, 0, 0)),
            _ => null
        };
    }
}
