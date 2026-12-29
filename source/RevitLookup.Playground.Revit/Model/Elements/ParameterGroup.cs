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

using RevitLookup.Playground.Revit.Model.Session;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Defines the groups of the parameters in the Properties palette.
/// </summary>
internal static class ParameterGroup
{
    public const string Construction = "Construction";
    public const string IdentityData = "Identity Data";
    public const string Structural = "Structural";
    public const string Other = "Other";

    private const string Constraints = "Constraints";
    private const string Dimensions = "Dimensions";
    private const string IfcParameters = "IFC Parameters";

    private static readonly string[] Names = [Constraints, Construction, Structural, Dimensions, IdentityData, IfcParameters, Other];

    /// <summary>
    ///     Finds the group of a parameter that Revit defines.
    /// </summary>
    /// <param name="builtInParameter">The identifier of the parameter.</param>
    /// <returns>The name of the group.</returns>
    public static string Find(BuiltInParameter builtInParameter)
    {
        return builtInParameter switch
        {
            BuiltInParameter.WALL_KEY_REF_PARAM or BuiltInParameter.WALL_BASE_CONSTRAINT or BuiltInParameter.WALL_BASE_OFFSET or BuiltInParameter.WALL_BOTTOM_IS_ATTACHED or BuiltInParameter.WALL_BOTTOM_EXTENSION_DIST_PARAM or BuiltInParameter.WALL_HEIGHT_TYPE or BuiltInParameter.WALL_USER_HEIGHT_PARAM or BuiltInParameter.WALL_TOP_OFFSET or BuiltInParameter.WALL_TOP_IS_ATTACHED or BuiltInParameter.WALL_TOP_EXTENSION_DIST_PARAM or BuiltInParameter.WALL_ATTR_ROOM_BOUNDING or BuiltInParameter.WALL_SINGLE_SLANT_ANGLE_FROM_VERTICAL or BuiltInParameter.RELATED_TO_MASS => Constraints,
            BuiltInParameter.FAMILY_LEVEL_PARAM or BuiltInParameter.INSTANCE_SILL_HEIGHT_PARAM or BuiltInParameter.HOST_ID_PARAM or BuiltInParameter.ROOM_LEVEL_ID => Constraints,
            BuiltInParameter.LEVEL_PARAM or BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM or BuiltInParameter.RBS_START_LEVEL_PARAM or BuiltInParameter.FAMILY_BASE_LEVEL_PARAM or BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM => Constraints,
            BuiltInParameter.WALL_ATTR_WIDTH_PARAM or BuiltInParameter.FLOOR_ATTR_DEFAULT_THICKNESS_PARAM => Construction,
            BuiltInParameter.WALL_STRUCTURAL_SIGNIFICANT or BuiltInParameter.WALL_STRUCTURAL_USAGE_PARAM => Structural,
            BuiltInParameter.CURVE_ELEM_LENGTH or BuiltInParameter.HOST_AREA_COMPUTED or BuiltInParameter.HOST_VOLUME_COMPUTED or BuiltInParameter.INSTANCE_HEAD_HEIGHT_PARAM or BuiltInParameter.ROOM_AREA or BuiltInParameter.ROOM_PERIMETER => Dimensions,
            BuiltInParameter.ROOM_HEIGHT or BuiltInParameter.ROOM_VOLUME or BuiltInParameter.HOST_PERIMETER_COMPUTED or BuiltInParameter.FLOOR_ATTR_THICKNESS_PARAM or BuiltInParameter.INSTANCE_LENGTH_PARAM or BuiltInParameter.RBS_CURVE_SURFACE_AREA or BuiltInParameter.RBS_CURVE_WIDTH_PARAM or BuiltInParameter.RBS_CURVE_HEIGHT_PARAM or BuiltInParameter.RBS_CURVE_DIAMETER_PARAM or BuiltInParameter.FAMILY_WIDTH_PARAM or BuiltInParameter.FAMILY_HEIGHT_PARAM => Dimensions,
            BuiltInParameter.IFC_GUID or BuiltInParameter.IFC_TYPE_GUID => IfcParameters,
            BuiltInParameter.ELEM_CATEGORY_PARAM or BuiltInParameter.ELEM_FAMILY_PARAM or BuiltInParameter.ELEM_TYPE_PARAM => Other,
            _ => IdentityData
        };
    }

    /// <summary>
    ///     Returns the identifier of a group.
    /// </summary>
    /// <param name="group">The name of the group.</param>
    /// <returns>The identifier in the Revit API.</returns>
    public static ForgeTypeId GetTypeId(string group)
    {
        return group is Other ? new ForgeTypeId("") : ApiIdentifiers.GetTypeIds("GroupTypeId").First(typeId => GetLabel(typeId) == group);
    }

    /// <summary>
    ///     Returns the name of a group.
    /// </summary>
    /// <param name="typeId">The identifier in the Revit API.</param>
    /// <returns>The name of the group.</returns>
    public static string GetLabel(ForgeTypeId typeId)
    {
        return typeId switch
        {
            { TypeId: "" } => Other,
            // The documentation of the Revit API contains the name of the property instead of the label
            { TypeId: "autodesk.parameter.group:geometry-1.0.0" } => Dimensions,
            _ => ApiIdentifiers.GetLabel(typeId)
        };
    }

    /// <summary>
    ///     Returns the position of a group in the palette.
    /// </summary>
    /// <param name="group">The name of the group.</param>
    /// <returns>The zero-based position.</returns>
    public static int GetPosition(string group)
    {
        return Names.IndexOf(group);
    }
}
