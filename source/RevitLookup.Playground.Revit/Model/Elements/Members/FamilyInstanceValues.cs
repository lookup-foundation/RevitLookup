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

using Bogus;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Geometry;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members of a family instance.
/// </summary>
internal static class FamilyInstanceValues
{
    /// <summary>
    ///     The distance from the center of a door to the points that select its rooms, in meters.
    /// </summary>
    /// <remarks>The International Building Code requires a landing of 44 inches at a door. The point is in its middle.</remarks>
    private const double CalculationDistance = 0.56;

    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleFamilyInstance instance, string memberName)
    {
        var category = instance.Category.Name;
        var isStructural = category.StartsWith("Structural", StringComparison.Ordinal);

        return memberName switch
        {
            "Mirrored" => IsMirrored(instance),
            "GetTransform" or "GetTotalTransform" or "Transform" => SampleGeometry.CreateTransform(GetOrigin(instance), GetHandOrientation(instance), GetFacingOrientation(instance)),
            "HandOrientation" => SampleGeometry.CreateDirection(GetHandOrientation(instance)),
            "FacingOrientation" => SampleGeometry.CreateDirection(GetFacingOrientation(instance)),
            "Room" when category == "Doors" => Object(FindRoom(instance, CalculationDistance)),
            "Room" => Object(isStructural ? null : FindRoom(instance, 0)),
            "ToRoom" => Object(category == "Doors" ? FindRoom(instance, CalculationDistance) : null),
            "FromRoom" => Object(category == "Doors" ? FindRoom(instance, -CalculationDistance) : null),
            // The model contains no spaces, and its families contain no shared families
            "Space" or "SuperComponent" or "ExtensionUtility" => NullObject,
            "GetSubComponentIds" or "GetFamilyPointPlacementReferences" => EmptyCollection,
            "HasSpatialElementCalculationPoint" => HasCalculationPoint(instance),
            "GetSpatialElementCalculationPoint" => HasCalculationPoint(instance) ? SampleGeometry.CreatePoint(GetOrigin(instance)) : new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The family instance has no spatial element calculation point."),
            "HasSpatialElementFromToCalculationPoints" => category == "Doors",
            "GetSpatialElementFromToCalculationPoints" => category == "Doors" ? Collection([CreateCalculationPoint("From", instance, -CalculationDistance), CreateCalculationPoint("To", instance, CalculationDistance)]) : new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The family instance has no spatial element from/to calculation points."),
            "CanFlipWorkPlane" => IsWorkPlaneBased(category),
            "IsWorkPlaneFlipped" => IsWorkPlaneBased(category) && instance.CreateRandom(memberName).Bool(0.08f),
            "CanRotate" => !instance.IsOpening && !instance.IsPanel,
            "CanSplit" => isStructural,
            "IsSlantedColumn" or "Invisible" or "IsAdaptiveComponentInstance" or "IsMassFamilyInstance" => false,
            "HostFace" => NullObject,
            "HasModifiedGeometry" => isStructural && instance.CreateRandom(memberName).Bool(0.3f),
            "CanFlipFramingEnds" => category == "Structural Framing",
            "GetCopingIds" => category == "Structural Framing" ? Collection(FindCopings(instance)) : EmptyCollection,
            "HasSweptProfile" => isStructural,
            "GetSweptProfile" => isStructural ? new SampleObject("Autodesk.Revit.DB.SweptProfile", "SweptProfile") : new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The family instance has no swept profile."),
            "StructuralUsage" when category == "Structural Framing" => Enumeration(instance.CreateRandom(memberName).WeightedRandom(["Girder", "Joist", "Purlin", "Other"], [0.5f, 0.35f, 0.1f, 0.05f])),
            "StructuralMaterialType" => Enumeration(GetStructuralMaterialType(instance)),
            "StructuralMaterialId" => ElementId(isStructural ? instance.Document.FindMaterial(MaterialSelection.GetStructuralMaterial(instance.Name)) : null),
            "MEPModel" => category is "Lighting Fixtures" or "Electrical Fixtures" or "Plumbing Fixtures" ? new SampleObject("Autodesk.Revit.DB.MEPModel", "MEPModel") : NullObject,
            "PanelType" => Object(instance.ElementType),
            "Lockable" => true,
            "FindHostPanel" => InvalidElementId,
            _ => default(SampleValue?)
        };
    }

    /// <summary>
    ///     Returns the class of the structural material.
    /// </summary>
    /// <param name="element">The instance or its type.</param>
    /// <returns>The name of the value in the Revit API.</returns>
    public static string GetStructuralMaterialType(SampleElement element)
    {
        return !element.Category.Name.StartsWith("Structural", StringComparison.Ordinal) ? "Undefined"
            : element.Name.StartsWith("Concrete", StringComparison.Ordinal) ? "Concrete"
            : "Steel";
    }

    /// <summary>
    ///     Determines whether a family has a point that selects the room. The author of a family adds it, and each instance of the family has it.
    /// </summary>
    /// <param name="element">The instance or its type.</param>
    /// <returns><see langword="true" /> if the family has the point; otherwise, <see langword="false" />.</returns>
    public static bool HasCalculationPoint(SampleElement element)
    {
        return element.Category.Name is not ("Doors" or "Windows" or "Curtain Panels") && SampleRandom.Create($"{element.Category.Name}/{FamilyNames.Get(element.Category, element.Name)}/CalculationPoint").Bool(0.4f);
    }

    /// <summary>
    ///     An instance is mirrored if a person exchanged only one pair of its sides.
    /// </summary>
    private static bool IsMirrored(SampleFamilyInstance instance)
    {
        return instance.IsOpening
            ? instance.FindValue("HandFlipped") is true != instance.FindValue("FacingFlipped") is true
            : instance.Category.Name is "Casework" or "Furniture" or "Plumbing Fixtures" && instance.CreateRandom("Mirrored").Bool(0.1f);
    }

    private static SpacePoint GetHandOrientation(SampleFamilyInstance instance)
    {
        var isReversed = instance.IsOpening ? instance.FindValue("HandFlipped") is true : IsMirrored(instance);

        return GetDirection(instance.Geometry!.Angle) * (isReversed ? -1 : 1);
    }

    private static SpacePoint GetFacingOrientation(SampleFamilyInstance instance)
    {
        return GetDirection(instance.Geometry!.Angle + PlanMotion.QuarterTurn) * (instance.FindValue("FacingFlipped") is true ? -1 : 1);
    }

    private static SpacePoint GetDirection(double angle)
    {
        var direction = new PlanMotion(angle, 0, 0).Direction;

        return new SpacePoint(direction.X, direction.Y, 0);
    }

    private static SpacePoint GetOrigin(SampleFamilyInstance instance)
    {
        return instance.Geometry!.Position ?? instance.Geometry.Axis!.Start;
    }

    private static SampleRoom? FindRoom(SampleFamilyInstance instance, double distance)
    {
        var point = GetOrigin(instance) + GetFacingOrientation(instance) * distance;

        return instance.Document.FindRoom(instance.Level!, new PlanPoint(point.X, point.Y));
    }

    private static SampleObject CreateCalculationPoint(string name, SampleFamilyInstance instance, double distance)
    {
        return SampleGeometry.CreatePointObject(name, SampleGeometry.CreatePoint(GetOrigin(instance) + GetFacingOrientation(instance) * distance));
    }

    private static bool IsWorkPlaneBased(string category)
    {
        return category is "Lighting Fixtures" or "Electrical Fixtures";
    }

    /// <summary>
    ///     Finds the next beam of the level, which cuts the end of the beam.
    /// </summary>
    private static IReadOnlyList<SampleElement> FindCopings(SampleFamilyInstance beam)
    {
        var random = beam.CreateRandom("GetCopingIds");
        var other = beam.Document.GetElements(beam.Category.Name).FirstOrDefault(element => element.Index > beam.Index && element.Level == beam.Level);

        return other is not null && GetStructuralMaterialType(beam) == "Steel" && random.Bool(0.2f) ? [other] : [];
    }
}
