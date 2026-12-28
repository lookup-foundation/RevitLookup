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

using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Represents a category with its elements in the medium project.
/// </summary>
/// <param name="Name">The name of the category.</param>
/// <param name="BuiltInCategory">The name of the category in the Revit API.</param>
/// <param name="ElementClass">The full name of the class of the elements.</param>
/// <param name="ElementCount">The number of the elements in the medium project, or <see langword="null" /> if the category completes the number of the model elements in each project.</param>
internal sealed record SampleCategory(string Name, string BuiltInCategory, string ElementClass, int? ElementCount)
{
    private static readonly string[] MaterialNames = ["Brick, Common", "Concrete Masonry Units", "Gypsum Wall Board", "Metal Stud Layer", "Rigid Insulation", "Glass, Clear Glazing", "Concrete, Cast-in-Place", "Oak, White"];
    private static readonly string[] RoomNames = ["Office", "Meeting", "Corridor", "Lobby", "Storage", "Restroom", "Kitchen"];

    /// <summary>
    ///     Gets the categories of the model.
    /// </summary>
    public static IReadOnlyList<SampleCategory> All { get; } =
    [
        new("Casework", "OST_Casework", "Autodesk.Revit.DB.FamilyInstance", 118) { HasLevel = true, TypeNames = ["Base Cabinet - 600", "Upper Cabinet - 600", "Counter Top", "Vanity Counter"] },
        new("Curtain Panels", "OST_CurtainWallPanels", "Autodesk.Revit.DB.Panel", ElementCount: null) { HasLevel = true, TypeClass = "Autodesk.Revit.DB.PanelType", TypeNames = ["Glazed", "Solid", "Empty Panel"] },
        new("Doors", "OST_Doors", "Autodesk.Revit.DB.FamilyInstance", 142) { HasLevel = true, TypeNames = ["Single Flush 900 x 2100", "Single Flush 800 x 2100", "Double Glass 1800 x 2100", "Curtain Wall Single Glass"] },
        new("Ducts", "OST_DuctCurves", "Autodesk.Revit.DB.Mechanical.Duct", 386) { HasLevel = true, TypeClass = "Autodesk.Revit.DB.Mechanical.DuctType", TypeNames = ["Rectangular Duct - Mitered Elbows", "Round Duct - Taps"] },
        new("Electrical Fixtures", "OST_ElectricalFixtures", "Autodesk.Revit.DB.FamilyInstance", 264) { HasLevel = true, TypeNames = ["Duplex Receptacle", "Data Device", "Floor Box"] },
        new("Floors", "OST_Floors", "Autodesk.Revit.DB.Floor", 23) { HasLevel = true, TypeClass = "Autodesk.Revit.DB.FloorType", TypeNames = ["Concrete 200 mm", "Wood Truss Joist 300 mm", "Raised Access Floor"] },
        new("Furniture", "OST_Furniture", "Autodesk.Revit.DB.FamilyInstance", 471) { HasLevel = true, TypeNames = ["Task Chair", "Desk 1525 x 762", "Table Round 1220", "Sofa 2130", "Shelving 915 x 2134"] },
        new("Generic Models", "OST_GenericModel", "Autodesk.Revit.DB.FamilyInstance", 96) { HasLevel = true, TypeNames = ["Opening Lintel", "Grab Bar", "Coat Hook"] },
        new("Grids", "OST_Grids", "Autodesk.Revit.DB.Grid", 14) { CreateName = static index => index < 8 ? $"{index + 1}" : $"{(char)('A' + index - 8)}" },
        new("Levels", "OST_Levels", "Autodesk.Revit.DB.Level", BuildingLayout.Levels.Count) { EmptyElementCount = 2, CreateName = static index => BuildingLayout.Levels[index].Name },
        new("Lighting Fixtures", "OST_LightingFixtures", "Autodesk.Revit.DB.FamilyInstance", 538) { HasLevel = true, TypeNames = ["Downlight 150", "Troffer 600 x 1200", "Pendant 480", "Exit Sign"] },
        new("Materials", "OST_Materials", "Autodesk.Revit.DB.Material", 131) { EmptyElementCount = MaterialNames.Length, CreateName = static index => index < MaterialNames.Length ? MaterialNames[index] : $"{MaterialNames[index % MaterialNames.Length]} ({index / MaterialNames.Length})" },
        new("Parking", "OST_Parking", "Autodesk.Revit.DB.FamilyInstance", 72) { HasLevel = true, TypeNames = ["Parking Space 2.7 x 5.4", "Accessible Space"] },
        new("Planting", "OST_Planting", "Autodesk.Revit.DB.FamilyInstance", 187) { HasLevel = true, TypeNames = ["Red Maple 9 m", "Boxwood 0.9 m", "Honey Locust 7.6 m"] },
        new("Plumbing Fixtures", "OST_PlumbingFixtures", "Autodesk.Revit.DB.FamilyInstance", 84) { HasLevel = true, TypeNames = ["Toilet Commercial Wall 3D", "Sink Wall 510 x 455", "Urinal Wall 3D"] },
        new("Rooms", "OST_Rooms", "Autodesk.Revit.DB.Architecture.Room", 76) { HasLevel = true, CreateName = static index => $"{RoomNames[index % RoomNames.Length]} {GetRoomNumber(index)}" },
        new("RVT Links", "OST_RvtLinks", "Autodesk.Revit.DB.RevitLinkInstance", 2) { CreateName = static index => index == 0 ? "Snowdon Towers Sample Structural.rvt" : "Snowdon Towers Sample HVAC.rvt" },
        new("Schedules", "OST_Schedules", "Autodesk.Revit.DB.ViewSchedule", 42) { CreateName = static index => index % 2 == 0 ? $"Room Finish Schedule {index / 2 + 1}" : $"Door Schedule {index / 2 + 1}" },
        new("Sheets", "OST_Sheets", "Autodesk.Revit.DB.ViewSheet", 37) { CreateName = static index => $"A{100 + index} - Plan" },
        new("Specialty Equipment", "OST_SpecialityEquipment", "Autodesk.Revit.DB.FamilyInstance", 29) { HasLevel = true, TypeNames = ["Elevator 1600 kg", "Fire Extinguisher", "Bike Rack"] },
        new("Structural Columns", "OST_StructuralColumns", "Autodesk.Revit.DB.FamilyInstance", 64) { HasLevel = true, TypeNames = ["Concrete Rectangular 450 x 600", "W Shapes W10X49"] },
        new("Structural Framing", "OST_StructuralFraming", "Autodesk.Revit.DB.FamilyInstance", 308) { HasLevel = true, TypeNames = ["W Shapes W12X26", "Concrete Beam 300 x 600", "HSS 6X6X.500"] },
        new("Views", "OST_Views", "Autodesk.Revit.DB.ViewPlan", 58) { EmptyElementCount = 2, CreateName = static index => index < BuildingLayout.Levels.Count ? BuildingLayout.Levels[index].Name : $"{BuildingLayout.Levels[index % BuildingLayout.Levels.Count].Name} - Area {index / BuildingLayout.Levels.Count}" },
        new("Walls", "OST_Walls", "Autodesk.Revit.DB.Wall", 412) { HasLevel = true, TypeClass = "Autodesk.Revit.DB.WallType", TypeNames = ["Interior - Partition", "Exterior - Brick on CMU", "Interior - Blockwork 140", "Curtain Wall Storefront", "Foundation - 300mm Concrete", "Retaining - 300mm Concrete"] },
        new("Windows", "OST_Windows", "Autodesk.Revit.DB.FamilyInstance", 163) { HasLevel = true, TypeNames = ["Fixed 915 x 1220", "Casement 610 x 1220", "Skylight 1180 x 1400"] }
    ];

    /// <summary>
    ///     Gets or initializes the number of the elements in the empty project.
    /// </summary>
    public int EmptyElementCount { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the elements are model elements, which belong to a level.
    /// </summary>
    public bool HasLevel { get; init; }

    /// <summary>
    ///     Gets or initializes the full name of the class of the types.
    /// </summary>
    public string TypeClass { get; init; } = "Autodesk.Revit.DB.FamilySymbol";

    /// <summary>
    ///     Gets or initializes the names of the types, or an empty list if the elements have no type.
    /// </summary>
    public IReadOnlyList<string> TypeNames { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the function that names an element by its index, or <see langword="null" /> if the element has the name of its type.
    /// </summary>
    public Func<int, string>? CreateName { get; init; }

    /// <summary>
    ///     Returns the number of a room by its index.
    /// </summary>
    /// <param name="index">The index of the room.</param>
    /// <returns>The number, which starts with the number of the storey.</returns>
    public static string GetRoomNumber(int index)
    {
        return $"{100 * (index / 20 + 1) + index % 20}";
    }

    /// <summary>
    ///     Counts the elements of a category in a model.
    /// </summary>
    /// <param name="size">The size of the model.</param>
    /// <returns>The number of the elements.</returns>
    /// <remarks>The large project repeats the model elements of the medium one.</remarks>
    public int GetElementCount(ModelSize size)
    {
        return size switch
        {
            ModelSize.Empty => EmptyElementCount,
            _ when ElementCount is null => GetModelElementCount(size) - All.Where(static category => category is { HasLevel: true, ElementCount: not null }).Sum(category => category.GetElementCount(size)),
            ModelSize.Large when HasLevel => ElementCount.Value * (GetModelElementCount(ModelSize.Large) / GetModelElementCount(ModelSize.Medium)),
            _ => ElementCount.Value
        };
    }

    /// <summary>
    ///     Returns the number of the model elements in a model.
    /// </summary>
    /// <param name="size">The size of the model.</param>
    /// <returns>The number without the elements that belong to no level: the levels, the grids, the views, the sheets, the schedules, the materials, and the links.</returns>
    public static int GetModelElementCount(ModelSize size)
    {
        return size switch
        {
            ModelSize.Empty => 0,
            ModelSize.Medium => 5_000,
            ModelSize.Large => 300_000,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, message: null)
        };
    }

    /// <summary>
    ///     Selects the type of an element.
    /// </summary>
    /// <param name="index">The index of the element.</param>
    /// <returns>The index of the type.</returns>
    /// <remarks>The first types are more frequent than the last ones.</remarks>
    public int GetTypeIndex(int index)
    {
        return index % 3 == 0 ? 0 : index * 7 % 13 * TypeNames.Count / 13;
    }

    /// <summary>
    ///     Creates the object of the category.
    /// </summary>
    /// <param name="document">The document with the elements.</param>
    /// <param name="key">The path that finds the object from any other one, or <see langword="null" /> if only a member returns it.</param>
    /// <returns>The object.</returns>
    public SampleObject CreateObject(SampleDocument document, string? key = null)
    {
        return new SampleObject("Autodesk.Revit.DB.Category", Name)
        {
            Key = key,
            Values = memberName => memberName switch
            {
                "Name" => Name,
                "BuiltInCategory" => Enumeration(BuiltInCategory),
                "Id" => new SampleObject("Autodesk.Revit.DB.ElementId", BuiltInCategory),
                "CategoryType" => Enumeration(Name is "Grids" or "Levels" ? "Annotation" : "Model"),
                "Material" => NullObject,
                "HasMaterialQuantities" => HasLevel,
                "LineColor" => Color("#000000"),
                "Parent" => NullObject,
                "IsVisibleInUI" or "IsCuttable" or "IsValid" or "AllowsBoundParameters" => true,
                "GetElements" => Collection(document.GetElements(Name)),
                _ => null
            }
        };
    }
}
