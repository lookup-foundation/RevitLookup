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

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Defines the groups of the parameters in the Properties palette.
/// </summary>
internal static class ParameterGroup
{
    public const string Construction = "Construction";
    public const string IdentityData = "Identity Data";
    public const string Structural = "Structural";

    private const string Constraints = "Constraints";
    private const string Dimensions = "Dimensions";
    private const string IfcParameters = "IFC Parameters";
    private const string Other = "Other";

    private static readonly string[] Names = [Constraints, Construction, Structural, Dimensions, IdentityData, IfcParameters, Other];

    /// <summary>
    ///     Finds the group of a parameter that Revit defines.
    /// </summary>
    /// <param name="builtInParameter">The name of the parameter in the Revit API.</param>
    /// <returns>The name of the group.</returns>
    public static string Find(string builtInParameter)
    {
        return builtInParameter switch
        {
            "WALL_KEY_REF_PARAM" or "WALL_BASE_CONSTRAINT" or "WALL_BASE_OFFSET" or "WALL_BOTTOM_IS_ATTACHED" or "WALL_BOTTOM_EXTENSION_DIST_PARAM" or "WALL_HEIGHT_TYPE" or "WALL_USER_HEIGHT_PARAM" or "WALL_TOP_OFFSET" or "WALL_TOP_IS_ATTACHED" or "WALL_TOP_EXTENSION_DIST_PARAM" or "WALL_ATTR_ROOM_BOUNDING" or "WALL_SINGLE_SLANT_ANGLE_FROM_VERTICAL" or "RELATED_TO_MASS" => Constraints,
            "FAMILY_LEVEL_PARAM" or "INSTANCE_SILL_HEIGHT_PARAM" or "HOST_ID_PARAM" or "ROOM_LEVEL_ID" => Constraints,
            "LEVEL_PARAM" or "FLOOR_HEIGHTABOVELEVEL_PARAM" or "RBS_START_LEVEL_PARAM" or "FAMILY_BASE_LEVEL_PARAM" or "INSTANCE_REFERENCE_LEVEL_PARAM" => Constraints,
            "WALL_ATTR_WIDTH_PARAM" or "FLOOR_ATTR_DEFAULT_THICKNESS_PARAM" => Construction,
            "WALL_STRUCTURAL_SIGNIFICANT" or "WALL_STRUCTURAL_USAGE_PARAM" => Structural,
            "CURVE_ELEM_LENGTH" or "HOST_AREA_COMPUTED" or "HOST_VOLUME_COMPUTED" or "INSTANCE_HEAD_HEIGHT_PARAM" or "ROOM_AREA" or "ROOM_PERIMETER" => Dimensions,
            "ROOM_HEIGHT" or "ROOM_VOLUME" or "HOST_PERIMETER_COMPUTED" or "FLOOR_ATTR_THICKNESS_PARAM" or "INSTANCE_LENGTH_PARAM" or "RBS_CURVE_SURFACE_AREA" or "RBS_CURVE_WIDTH_PARAM" or "RBS_CURVE_HEIGHT_PARAM" or "RBS_CURVE_DIAMETER_PARAM" or "FAMILY_WIDTH_PARAM" or "FAMILY_HEIGHT_PARAM" => Dimensions,
            "IFC_GUID" or "IFC_TYPE_GUID" => IfcParameters,
            "ELEM_CATEGORY_PARAM" or "ELEM_FAMILY_PARAM" or "ELEM_TYPE_PARAM" => Other,
            _ => IdentityData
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
