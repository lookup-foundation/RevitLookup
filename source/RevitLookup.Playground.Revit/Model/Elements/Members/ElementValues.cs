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
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members that each element has.
/// </summary>
internal static class ElementValues
{
    private const string StructuralLink = "Snowdon Towers Sample Structural.rvt";

    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="element">The element or the type.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleElement element, string memberName)
    {
        return FindClassValue(element, memberName) ?? PhaseValues.Find(element, memberName) ?? FindCommonValue(element, memberName);
    }

    private static SampleValue? FindClassValue(SampleElement element, string memberName)
    {
        return element switch
        {
            SampleElementType => null,
            SampleFamilyInstance instance => FamilyInstanceValues.Find(instance, memberName),
            SampleFloor floor => FloorValues.Find(floor, memberName),
            SampleDuct duct => DuctValues.Find(duct, memberName),
            { Category.Name: "Views" or "Sheets" or "Schedules" } => ViewValues.Find(element, memberName),
            { Category.Name: "Levels" or "Grids" } => DatumValues.Find(element, memberName),
            { Category.Name: "Materials" } => MaterialValues.Find(element, memberName),
            _ => null
        };
    }

    private static SampleValue? FindCommonValue(SampleElement element, string memberName)
    {
        var category = element.Category;

        return memberName switch
        {
            "Pinned" => IsPinned(element),
            "DesignOption" => Object(IdentityValues.FindDesignOption(element)),
            "GroupId" => ElementId(IdentityValues.FindGroup(element)),
            "AssemblyInstanceId" => ElementId(IdentityValues.FindAssembly(element)),
            // Only an annotation or a detail belongs to one view
            "OwnerViewId" => InvalidElementId,
            "ViewSpecific" or "IsTransient" or "IsExternalFileReference" or "RefersToExternalResourceReferences" or "IsMonitoringLocalElement" => false,
            "CanBeLocked" => category.HasLevel || category.Name is "Grids" or "Levels",
            "CanBeMirrored" => element is not SampleElementType && (category.HasLevel || category.Name == "Grids") && category.Name is not ("Curtain Panels" or "Rooms"),
            "CanHaveTypeAssigned" => element.ElementType is not null,
            "GetValidTypes" => element.ElementType is null ? EmptyCollection : Collection(element.Document.GetElementTypes(category.Name)),
            "IsMonitoringLinkElement" => FindMonitoredLink(element) is not null,
            "GetMonitoredLinkElementIds" => FindMonitoredLink(element) is { } link ? Collection([link]) : EmptyCollection,
            "GetJoinedElements" => Collection(FindJoinedElements(element)),
            "GetEntitySchemaGuids" => Collection([.. SchemaEntities.GetSchemas(element).Select(static schema => new SampleObject("System.Guid", schema.Guid) { Description = schema.Name })]),
            "GetEntity" => SchemaEntities.GetSchemas(element) is { Count: > 0 } schemas ? Variants("Autodesk.Revit.DB.ExtensibleStorage.Entity", [.. schemas.Select(static schema => (schema.Name, $"{schema.FieldCount} fields"))]) : NullObject,
            "Location" or "BoundingBox" or "Geometry" => NullObject,
            _ => default(SampleValue?)
        };
    }

    private static bool IsPinned(SampleElement element)
    {
        var share = element.Category.Name switch
        {
            "RVT Links" => 1,
            "Grids" or "Levels" => 0.9f,
            "Structural Columns" => 0.4f,
            _ when element is SampleElementType || !element.Category.HasLevel => 0,
            _ => 0.05f
        };

        return element.CreateRandom("Pinned").Bool(share);
    }

    /// <summary>
    ///     Finds the link whose element the element follows. The architects copy the grids and the levels of the structural model.
    /// </summary>
    private static SampleElement? FindMonitoredLink(SampleElement element)
    {
        return element.Category.Name is "Grids" or "Levels" && element.CreateRandom("IsMonitoringLinkElement").Bool(0.6f)
            ? element.Document.GetElements("RVT Links").FirstOrDefault(static link => link.Name == StructuralLink)
            : null;
    }

    /// <summary>
    ///     Finds the walls and the floors whose geometry a person joined. The relation is mutual.
    /// </summary>
    private static IReadOnlyList<SampleElement> FindJoinedElements(SampleElement element)
    {
        return element switch
        {
            SampleWall wall => [.. element.Document.GetElements("Floors").OfType<SampleFloor>().Where(floor => IsJoined(wall, floor))],
            SampleFloor floor => [.. element.Document.GetElements("Walls").OfType<SampleWall>().Where(wall => IsJoined(wall, floor))],
            _ => []
        };
    }

    private static bool IsJoined(SampleWall wall, SampleFloor floor)
    {
        // Revit joins only the elements of the same design option
        return wall.Level == floor.Level && IdentityValues.FindDesignOption(wall) is null && SampleRandom.Create($"Joined/{wall.Index}/{floor.Index}").Bool(0.5f) && wall.Geometry!.Box.Intersects(floor.Geometry!.Box);
    }
}
