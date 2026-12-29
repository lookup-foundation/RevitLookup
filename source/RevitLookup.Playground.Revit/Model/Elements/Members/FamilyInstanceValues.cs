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

using Autodesk.Revit.DB.Structure;
using RevitLookup.Playground.Revit.Model.Geometry;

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
    ///     Selects the method that places the instances of a type.
    /// </summary>
    /// <param name="symbol">The type.</param>
    /// <returns>The method.</returns>
    public static FamilyPlacementType GetPlacementType(SampleElement symbol)
    {
        return symbol.Category.Name switch
        {
            "Doors" or "Windows" => FamilyPlacementType.OneLevelBasedHosted,
            "Structural Framing" => FamilyPlacementType.CurveDrivenStructural,
            "Structural Columns" => FamilyPlacementType.TwoLevelsBased,
            "Lighting Fixtures" or "Electrical Fixtures" => FamilyPlacementType.WorkPlaneBased,
            _ => FamilyPlacementType.OneLevelBased
        };
    }

    /// <summary>
    ///     Selects the structural material of a family.
    /// </summary>
    /// <param name="element">The instance or the type.</param>
    /// <returns>The kind of the material.</returns>
    public static StructuralMaterialType GetStructuralMaterialType(SampleElement element)
    {
        return !element.Category.Name.StartsWith("Structural", StringComparison.Ordinal) ? StructuralMaterialType.Undefined
            : element.Name.StartsWith("Concrete", StringComparison.Ordinal) ? StructuralMaterialType.Concrete
            : StructuralMaterialType.Steel;
    }

    /// <summary>
    ///     Determines whether the family contains the point that selects the room.
    /// </summary>
    /// <param name="element">The instance.</param>
    /// <returns><see langword="true" /> if the family contains the point; otherwise, <see langword="false" />.</returns>
    public static bool HasCalculationPoint(SampleElement element)
    {
        return element.Category.Name is not ("Doors" or "Windows" or "Curtain Panels") && SampleRandom.Create($"{element.Category.Name}/{FamilyNames.Get(element.Category, element.Name)}/CalculationPoint").Bool(0.4f);
    }

    /// <summary>
    ///     Determines whether an instance is a reflection of its family.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <returns><see langword="true" /> for a reflection; otherwise, <see langword="false" />.</returns>
    public static bool IsMirrored(SampleFamilyInstance instance)
    {
        return instance.IsOpening
            ? instance.IsHandFlipped != instance.IsFacingFlipped
            : instance.Category.Name is "Casework" or "Furniture" or "Plumbing Fixtures" && instance.CreateRandom("Mirrored").Bool(0.1f);
    }

    /// <summary>
    ///     Calculates the direction of the handle.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <returns>The direction.</returns>
    public static SpacePoint GetHandOrientation(SampleFamilyInstance instance)
    {
        var isReversed = instance.IsOpening ? instance.IsHandFlipped : IsMirrored(instance);

        return GetDirection(instance.Angle) * (isReversed ? -1 : 1);
    }

    /// <summary>
    ///     Calculates the direction of the front side.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <returns>The direction.</returns>
    public static SpacePoint GetFacingOrientation(SampleFamilyInstance instance)
    {
        return GetDirection(instance.Angle + PlanMotion.QuarterTurn) * (instance.IsFacingFlipped ? -1 : 1);
    }

    /// <summary>
    ///     Creates the place of an instance.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <returns>The transformation from the coordinates of the family.</returns>
    public static Transform CreateTransform(SampleFamilyInstance instance)
    {
        return new Transform(SampleGeometry.CreatePoint(GetOrigin(instance)), SampleGeometry.CreateDirection(GetHandOrientation(instance)), SampleGeometry.CreateDirection(GetFacingOrientation(instance)));
    }

    /// <summary>
    ///     Finds a room of an instance.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <param name="side">The side of a door, or the center for the room that contains the instance.</param>
    /// <returns>The room, or <see langword="null" /> if the place is in none. Only a door connects two rooms.</returns>
    public static SampleRoom? FindRoom(SampleFamilyInstance instance, Side side)
    {
        var isDoor = instance.Category.Name == "Doors";
        if (instance.IsStructural || !isDoor && side is not Side.Center)
        {
            return null;
        }

        var distance = isDoor ? side is Side.From ? -CalculationDistance : CalculationDistance : 0;
        var point = GetOrigin(instance) + GetFacingOrientation(instance) * distance;

        return instance.Document.FindRoom(instance.Level!, new PlanPoint(point.X, point.Y));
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
}

/// <summary>
///     Determines the side of a door.
/// </summary>
internal enum Side
{
    /// <summary>
    ///     The place of the instance.
    /// </summary>
    Center,

    /// <summary>
    ///     The back side.
    /// </summary>
    From,

    /// <summary>
    ///     The front side.
    /// </summary>
    To
}
