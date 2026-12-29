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

using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Geometry;

/// <summary>
///     Creates the values of the members that each object of the geometry has.
/// </summary>
internal static class GeometryValues
{
    /// <summary>
    ///     The face of a wall that has the last material of its layers.
    /// </summary>
    private const string InteriorFace = "Interior";

    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="element">The element with the geometry, or <see langword="null" /> for a curve that belongs to none.</param>
    /// <param name="name">The name of the object, which selects the material of a face.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleElement? element, string name, string memberName)
    {
        return memberName switch
        {
            "Visibility" => Enumeration("Visible"),
            "GraphicsStyleId" => InvalidElementId,
            "IsElementGeometry" => element is not null,
            "IsReadOnly" => element is not null,
            "InternalMaterialElement" or "MaterialElement" => Object(FindMaterial(element, name)),
            "MaterialElementId" => ElementId(FindMaterial(element, name)),
            "Reference" or "getReference" or "getReferenceForAPIUser" or "getCopyOfReference" => element is null ? NullObject : CreateReference(element, GetReferenceType(name)),
            "getDocument" => element is null ? NullObject : element.Document,
            "getBackwardReference" => NullObject,
            "HasRegions" => false,
            "GetRegions" => EmptyCollection,
            "OrientationMatchesSurfaceOrientation" => true,
            _ => default(SampleValue?)
        };
    }

    /// <summary>
    ///     Creates a reference to an element or to a part of its geometry.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="referenceType">The name of the type in the Revit API.</param>
    /// <returns>The object. A reference that no person picked has no point.</returns>
    public static SampleObject CreateReference(SampleElement element, string referenceType)
    {
        return new SampleObject("Autodesk.Revit.DB.Reference", "Reference")
        {
            Description = $"{element.Id}",
            Values = memberName => memberName switch
            {
                "ElementId" => element,
                "LinkedElementId" => InvalidElementId,
                "ElementReferenceType" => Enumeration(referenceType),
                "GlobalPoint" or "UVPoint" => NullObject,
                "IsReadOnly" => true,
                "getGeometryObject" => NullObject,
                _ => null
            }
        };
    }

    private static string GetReferenceType(string name)
    {
        return name is "Edge" or "Line" or "Arc" ? "REFERENCE_TYPE_LINEAR" : "REFERENCE_TYPE_SURFACE";
    }

    private static SampleElement? FindMaterial(SampleElement? element, string name)
    {
        return element is not null && MaterialSelection.GetNames(element) is { Count: > 0 } names ? element.Document.FindMaterial(name == InteriorFace ? names[^1] : names[0]) : null;
    }
}
