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
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Units;
using static RevitLookup.Playground.Revit.Model.SampleValues;
using static RevitLookup.Playground.Revit.Model.Units.SampleQuantity;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Creates the parameters of the elements.
/// </summary>
internal static class ElementParameters
{
    private const string Text = "System.String";
    private const string Integer = "System.Int32";
    private const string Number = "System.Double";
    private const string ElementId = "Autodesk.Revit.DB.ElementId";

    private static readonly string[] YesNo = ["No", "Yes"];

    /// <summary>
    ///     Creates the parameters of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The parameters in the order of the groups in the Properties palette and of their names.</returns>
    public static IReadOnlyList<SampleParameter> Create(SampleElement element)
    {
        IEnumerable<SampleParameter> parameters = element switch
        {
            SampleElementType => CreateTypeParameters(element),
            SampleWall wall => [.. CreateCommonParameters(element), .. CreateWallParameters(wall)],
            SampleRoom room => [.. CreateCommonParameters(element), .. CreateRoomParameters(room)],
            SampleFloor floor => [.. CreateCommonParameters(element), .. CreateFloorParameters(floor)],
            SampleDuct duct => [.. CreateCommonParameters(element), .. CreateDuctParameters(duct)],
            SampleFamilyInstance { IsOpening: true } opening => [.. CreateCommonParameters(element), .. CreateOpeningParameters(opening)],
            SampleFamilyInstance { Category.Name: "Structural Columns" or "Structural Framing" } instance => [.. CreateCommonParameters(element), .. CreateStructureParameters(instance)],
            _ => CreateCommonParameters(element)
        };

        return parameters.OrderBy(static parameter => ParameterGroup.GetPosition(parameter.Group)).ThenBy(static parameter => parameter.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static IEnumerable<SampleParameter> CreateCommonParameters(SampleElement element)
    {
        yield return new SampleParameter(element, "Category", "ELEM_CATEGORY_PARAM", ElementId) { Value = element.Category.Name, IsReadOnly = true };
        yield return new SampleParameter(element, "Comments", "ALL_MODEL_INSTANCE_COMMENTS", Text) { Value = SampleValues.Text(IdentityValues.CreateComment(element)) };
        yield return new SampleParameter(element, "Design Option", "DESIGN_OPTION_ID", ElementId) { Value = SampleValues.ElementId(IdentityValues.FindDesignOption(element)), IsReadOnly = true };
        yield return new SampleParameter(element, "Edited by", "EDITED_BY", Text) { Value = "", IsReadOnly = true };
        yield return new SampleParameter(element, "Image", "ALL_MODEL_IMAGE", ElementId) { Value = InvalidElementId };
        yield return new SampleParameter(element, "IfcGUID", "IFC_GUID", Text) { Value = element.IfcGuid };
        yield return new SampleParameter(element, SampleParameter.MarkName, "ALL_MODEL_MARK", Text) { Value = SampleValues.Text(element.OriginalMark) };

        if (element.ElementType is { } elementType)
        {
            yield return new SampleParameter(element, "Family", "ELEM_FAMILY_PARAM", ElementId) { Value = GetFamilyName(element), IsReadOnly = true };
            yield return new SampleParameter(element, "Type", "ELEM_TYPE_PARAM", ElementId) { Value = elementType };
        }
    }

    private static IEnumerable<SampleParameter> CreateWallParameters(SampleWall wall)
    {
        // The faces of an inclined wall are higher than the wall
        var areaSquareMeters = wall.LengthMillimeters * wall.HeightMillimeters / 1_000_000 / Math.Cos(wall.SlantAngle);

        yield return CreateQuantity(wall, "Length", "CURVE_ELEM_LENGTH", FromMillimeters(wall.LengthMillimeters), isReadOnly: true);
        yield return CreateQuantity(wall, "Unconnected Height", "WALL_USER_HEIGHT_PARAM", FromMillimeters(wall.HeightMillimeters));
        yield return CreateQuantity(wall, "Base Offset", "WALL_BASE_OFFSET", FromMillimeters((wall.BaseMeters - wall.Level!.ElevationMeters) * 1000));
        yield return CreateQuantity(wall, "Top Offset", "WALL_TOP_OFFSET", FromMillimeters(wall.TopLevel is { } topLevel ? (wall.TopMeters - topLevel.ElevationMeters) * 1000 : 0));
        yield return CreateQuantity(wall, "Base Extension Distance", "WALL_BOTTOM_EXTENSION_DIST_PARAM", FromMillimeters(0), isReadOnly: true);
        yield return CreateQuantity(wall, "Top Extension Distance", "WALL_TOP_EXTENSION_DIST_PARAM", FromMillimeters(0), isReadOnly: true);
        yield return CreateQuantity(wall, "Area", "HOST_AREA_COMPUTED", FromSquareMeters(areaSquareMeters), isReadOnly: true);
        yield return CreateQuantity(wall, "Volume", "HOST_VOLUME_COMPUTED", FromCubicMeters(areaSquareMeters * wall.WidthMillimeters / 1000), isReadOnly: true);

        if (wall.SlantAngle is not 0 and var slantAngle)
        {
            yield return CreateQuantity(wall, "Angle From Vertical", "WALL_SINGLE_SLANT_ANGLE_FROM_VERTICAL", new SampleQuantity(slantAngle, QuantityKind.Angle));
        }

        yield return new SampleParameter(wall, "Studs at 16\"", builtInParameter: null, Text) { Value = SampleValues.Text(WallProperties.GetStudMaterial(wall)) };
        yield return new SampleParameter(wall, "Fire Compartment", builtInParameter: null, Text) { Group = ParameterGroup.Construction, Value = WallProperties.GetFireCompartment(wall) };
        yield return new SampleParameter(wall, "Fire Compartment", builtInParameter: null, Text) { Group = ParameterGroup.IdentityData, Value = WallProperties.GetZone(wall) };
        yield return CreateLevel(wall, "Base Constraint", "WALL_BASE_CONSTRAINT");
        yield return new SampleParameter(wall, "Top Constraint", "WALL_HEIGHT_TYPE", ElementId) { Value = SampleValues.ElementId(wall.FindTopLevel()) };
        yield return CreateOption(wall, "Location Line", "WALL_KEY_REF_PARAM", WallProperties.GetLocationLine(wall), ["Wall Centerline", "Core Centerline", "Finish Face: Exterior", "Finish Face: Interior", "Core Face: Exterior", "Core Face: Interior"]);
        yield return CreateOption(wall, "Structural Usage", "WALL_STRUCTURAL_USAGE_PARAM", wall.StructuralUsage, ["Non-bearing", "Bearing", "Shear", "Structural combined"]);
        yield return CreateOption(wall, "Structural", "WALL_STRUCTURAL_SIGNIFICANT", wall.IsStructural ? 1 : 0, YesNo);
        yield return CreateOption(wall, "Room Bounding", "WALL_ATTR_ROOM_BOUNDING", WallProperties.IsRoomBounding(wall) ? 1 : 0, YesNo);
        yield return CreateOption(wall, "Base is Attached", "WALL_BOTTOM_IS_ATTACHED", WallProperties.IsAttached(wall, "Base") ? 1 : 0, YesNo, isReadOnly: true);
        yield return CreateOption(wall, "Top is Attached", "WALL_TOP_IS_ATTACHED", WallProperties.IsAttached(wall, "Top") ? 1 : 0, YesNo, isReadOnly: true);
        yield return CreateOption(wall, "Related to Mass", "RELATED_TO_MASS", 0, YesNo, isReadOnly: true);
    }

    private static IEnumerable<SampleParameter> CreateRoomParameters(SampleRoom room)
    {
        yield return new SampleParameter(room, "Number", "ROOM_NUMBER", Text) { Value = SampleCategory.GetRoomNumber(room.Index) };
        yield return new SampleParameter(room, "Name", "ROOM_NAME", Text) { Value = room.Name.Split(' ')[0] };
        yield return new SampleParameter(room, "Level", "ROOM_LEVEL_ID", ElementId) { Value = GetLevel(room), IsReadOnly = true };
        yield return CreateQuantity(room, "Area", "ROOM_AREA", FromSquareMeters(room.Solid.Section.Area), isReadOnly: true);
        yield return CreateQuantity(room, "Perimeter", "ROOM_PERIMETER", FromMillimeters(room.Solid.Section.Perimeter * 1000), isReadOnly: true);
        yield return CreateQuantity(room, "Unbounded Height", "ROOM_HEIGHT", FromMillimeters(room.Solid.Length * 1000), isReadOnly: true);
        yield return CreateQuantity(room, "Volume", "ROOM_VOLUME", FromCubicMeters(room.Solid.Volume), isReadOnly: true);
    }

    private static IEnumerable<SampleParameter> CreateFloorParameters(SampleFloor floor)
    {
        yield return CreateLevel(floor, "Level", "LEVEL_PARAM");
        yield return CreateQuantity(floor, "Height Offset From Level", "FLOOR_HEIGHTABOVELEVEL_PARAM", FromMillimeters(0));
        yield return CreateQuantity(floor, "Area", "HOST_AREA_COMPUTED", FromSquareMeters(floor.Solid.Section.Area), isReadOnly: true);
        yield return CreateQuantity(floor, "Perimeter", "HOST_PERIMETER_COMPUTED", FromMillimeters(floor.Solid.Section.Perimeter * 1000), isReadOnly: true);
        yield return CreateQuantity(floor, "Thickness", "FLOOR_ATTR_THICKNESS_PARAM", FromMillimeters(floor.ThicknessMillimeters), isReadOnly: true);
        yield return CreateQuantity(floor, "Volume", "HOST_VOLUME_COMPUTED", FromCubicMeters(floor.Solid.Volume), isReadOnly: true);
    }

    private static IEnumerable<SampleParameter> CreateDuctParameters(SampleDuct duct)
    {
        yield return CreateLevel(duct, "Reference Level", "RBS_START_LEVEL_PARAM");
        yield return CreateQuantity(duct, "Length", "CURVE_ELEM_LENGTH", FromMillimeters(duct.Solid.Length * 1000), isReadOnly: true);
        yield return CreateQuantity(duct, "Area", "RBS_CURVE_SURFACE_AREA", FromSquareMeters(duct.Solid.Section.Perimeter * duct.Solid.Length), isReadOnly: true);

        if (duct.IsRound)
        {
            yield return CreateQuantity(duct, "Diameter", "RBS_CURVE_DIAMETER_PARAM", FromMillimeters(duct.Width * 1000));
        }
        else
        {
            yield return CreateQuantity(duct, "Width", "RBS_CURVE_WIDTH_PARAM", FromMillimeters(duct.Width * 1000));
            yield return CreateQuantity(duct, "Height", "RBS_CURVE_HEIGHT_PARAM", FromMillimeters(duct.Height * 1000));
        }
    }

    private static IEnumerable<SampleParameter> CreateStructureParameters(SampleFamilyInstance instance)
    {
        var solid = instance.Geometry!.Solid!;

        yield return instance.Category.Name == "Structural Columns" ? CreateLevel(instance, "Base Level", "FAMILY_BASE_LEVEL_PARAM") : CreateLevel(instance, "Reference Level", "INSTANCE_REFERENCE_LEVEL_PARAM");
        yield return CreateQuantity(instance, "Length", "INSTANCE_LENGTH_PARAM", FromMillimeters(solid.Length * 1000), isReadOnly: true);
        yield return CreateQuantity(instance, "Volume", "HOST_VOLUME_COMPUTED", FromCubicMeters(solid.Volume), isReadOnly: true);
    }

    private static IEnumerable<SampleParameter> CreateOpeningParameters(SampleFamilyInstance opening)
    {
        var host = opening.FindHost();

        yield return CreateLevel(opening, "Level", "FAMILY_LEVEL_PARAM");
        yield return new SampleParameter(opening, "Host Id", "HOST_ID_PARAM", ElementId) { Value = host is not null ? host : InvalidElementId, IsReadOnly = true };

        if (host is not null)
        {
            var box = opening.Geometry!.Box;
            var elevation = opening.Level!.ElevationMeters;

            yield return CreateQuantity(opening, "Head Height", "INSTANCE_HEAD_HEIGHT_PARAM", FromMillimeters((box.Maximum.Z - elevation) * 1000));
            yield return CreateQuantity(opening, "Sill Height", "INSTANCE_SILL_HEIGHT_PARAM", FromMillimeters((box.Minimum.Z - elevation) * 1000));
        }
    }

    private static IEnumerable<SampleParameter> CreateTypeParameters(SampleElement elementType)
    {
        yield return new SampleParameter(elementType, "Family Name", "ALL_MODEL_FAMILY_NAME", Text) { Value = GetFamilyName(elementType), IsReadOnly = true };
        yield return new SampleParameter(elementType, "Type Name", "ALL_MODEL_TYPE_NAME", Text) { Value = elementType.Name };
        yield return new SampleParameter(elementType, "Type Comments", "ALL_MODEL_TYPE_COMMENTS", Text) { Value = SampleValues.Text(IdentityValues.CreateComment(elementType)) };
        yield return new SampleParameter(elementType, "Type IfcGUID", "IFC_TYPE_GUID", Text) { Value = elementType.IfcGuid };
        yield return new SampleParameter(elementType, "Type Mark", "ALL_MODEL_TYPE_MARK", Text) { Value = SampleValues.Text(TypeIdentity.CreateMark(elementType)) };
        yield return new SampleParameter(elementType, "Manufacturer", "ALL_MODEL_MANUFACTURER", Text) { Value = SampleValues.Text(TypeIdentity.FindManufacturer(elementType)) };

        switch (elementType.Category.Name)
        {
            case "Walls" when WallStructure.GetWidth(elementType.Name) is var width and > 0:
                yield return CreateQuantity(elementType, "Width", "WALL_ATTR_WIDTH_PARAM", FromMillimeters(width), isReadOnly: true);
                break;
            case "Floors":
                yield return CreateQuantity(elementType, "Default Thickness", "FLOOR_ATTR_DEFAULT_THICKNESS_PARAM", FromMillimeters(FloorLayout.GetThickness(elementType.Name) * 1000), isReadOnly: true);
                break;
            case "Doors" or "Windows":
                var size = OpeningLayout.GetSize(elementType.Name);
                yield return CreateQuantity(elementType, "Width", "FAMILY_WIDTH_PARAM", FromMillimeters(size.Width * 1000));
                yield return CreateQuantity(elementType, "Height", "FAMILY_HEIGHT_PARAM", FromMillimeters(size.Height * 1000));
                break;
        }
    }

    private static SampleParameter CreateQuantity(SampleElement element, string name, string builtInParameter, SampleQuantity quantity, bool isReadOnly = false)
    {
        return new SampleParameter(element, name, builtInParameter, Number) { Value = quantity, IsReadOnly = isReadOnly };
    }

    private static SampleParameter CreateOption(SampleElement element, string name, string builtInParameter, int selectedIndex, string[] options, bool isReadOnly = false)
    {
        return new SampleParameter(element, name, builtInParameter, Integer) { Value = Enumeration(options[selectedIndex]), Options = options, IsReadOnly = isReadOnly };
    }

    private static SampleParameter CreateLevel(SampleElement element, string name, string builtInParameter)
    {
        return new SampleParameter(element, name, builtInParameter, ElementId) { Value = GetLevel(element) };
    }

    private static SampleValue GetLevel(SampleElement element)
    {
        return element.FindLevel() is { } level ? level : InvalidElementId;
    }

    private static string GetFamilyName(SampleElement element)
    {
        return FamilyNames.Get(element.Category, element.Name);
    }
}
