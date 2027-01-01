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
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements.Members;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents a category with its elements in the medium project.
/// </summary>
/// <param name="Name">The name of the category.</param>
/// <param name="Identifier">The identifier of the category in the Revit API.</param>
/// <param name="ElementCount">The number of the elements in the medium project, or <see langword="null" /> if the category completes the number of the model elements in each project.</param>
internal sealed record SampleCategory(string Name, BuiltInCategory Identifier, int? ElementCount)
{
    /// <summary>
    ///     Gets the categories of the model.
    /// </summary>
    public static IReadOnlyList<SampleCategory> All { get; } =
    [
        new("Casework", BuiltInCategory.OST_Casework, 118) { HasLevel = true, TypeNames = ["Base Cabinet - 600", "Upper Cabinet - 600", "Counter Top", "Vanity Counter"] },
        new("Curtain Panels", BuiltInCategory.OST_CurtainWallPanels, ElementCount: null) { HasLevel = true, TypeNames = ["Glazed", "Solid", "Empty Panel"] },
        new("Doors", BuiltInCategory.OST_Doors, 142) { HasLevel = true, TypeNames = ["Single Flush 900 x 2100", "Single Flush 800 x 2100", "Double Glass 1800 x 2100", OpeningLayout.CurtainWallDoorType] },
        new("Ducts", BuiltInCategory.OST_DuctCurves, 386) { HasLevel = true, TypeNames = ["Rectangular Duct - Mitered Elbows", DuctLayout.RoundType] },
        new("Electrical Fixtures", BuiltInCategory.OST_ElectricalFixtures, 264) { HasLevel = true, TypeNames = ["Duplex Receptacle", "Data Device", "Floor Box"] },
        new("Floors", BuiltInCategory.OST_Floors, 23) { HasLevel = true, TypeNames = [.. FloorConstructions.All.Select(static construction => construction.Name)], SelectType = FloorConstructions.GetTypeIndex },
        new("Furniture", BuiltInCategory.OST_Furniture, 471) { HasLevel = true, TypeNames = ["Task Chair", "Desk 1525 x 762", "Table Round 1220", "Sofa 2130", "Shelving 915 x 2134"] },
        new("Generic Models", BuiltInCategory.OST_GenericModel, 96) { HasLevel = true, TypeNames = ["Opening Lintel", "Grab Bar", "Coat Hook"] },
        new("Grids", BuiltInCategory.OST_Grids, GridLayout.Count) { CreateName = GridLayout.GetName },
        new("Levels", BuiltInCategory.OST_Levels, BuildingLayout.Levels.Count) { EmptyElementCount = 2, CreateName = static index => BuildingLayout.Levels[index].Name },
        new("Lighting Fixtures", BuiltInCategory.OST_LightingFixtures, 538) { HasLevel = true, TypeNames = ["Downlight 150", "Troffer 600 x 1200", "Pendant 480", "Exit Sign"] },
        new("Materials", BuiltInCategory.OST_Materials, BuildingMaterials.All.Count) { EmptyElementCount = BuildingMaterials.EmptyProjectCount, CreateName = static index => BuildingMaterials.All[index].Name },
        new("Parking", BuiltInCategory.OST_Parking, 72) { HasLevel = true, TypeNames = ["Parking Space 2.7 x 5.4", "Accessible Space"] },
        new("Planting", BuiltInCategory.OST_Planting, 187) { HasLevel = true, TypeNames = ["Red Maple 9 m", "Boxwood 0.9 m", "Honey Locust 7.6 m"] },
        new("Plumbing Fixtures", BuiltInCategory.OST_PlumbingFixtures, 84) { HasLevel = true, TypeNames = ["Toilet Commercial Wall 3D", "Sink Wall 510 x 455", "Urinal Wall 3D"] },
        new("Rooms", BuiltInCategory.OST_Rooms, 76) { HasLevel = true, CreateName = static index => $"{RoomLayout.GetName(index)} {GetRoomNumber(index)}" },
        new("RVT Links", BuiltInCategory.OST_RvtLinks, 2) { CreateName = static index => index == 0 ? "Snowdon Towers Sample Structural.rvt" : "Snowdon Towers Sample HVAC.rvt" },
        new("Schedules", BuiltInCategory.OST_Schedules, 42) { CreateName = ViewNames.GetScheduleName },
        new("Sheets", BuiltInCategory.OST_Sheets, SheetLayout.SheetCount) { CreateName = static index => $"{SheetLayout.GetNumber(index)} - {SheetLayout.GetTitle(index)}" },
        new("Specialty Equipment", BuiltInCategory.OST_SpecialityEquipment, 29) { HasLevel = true, TypeNames = ["Elevator 1600 kg", "Fire Extinguisher", "Bike Rack"] },
        new("Structural Columns", BuiltInCategory.OST_StructuralColumns, 64) { HasLevel = true, TypeNames = ["Concrete Rectangular 450 x 600", "W Shapes W10X49", "Concrete Round 600"] },
        new("Structural Framing", BuiltInCategory.OST_StructuralFraming, 308) { HasLevel = true, TypeNames = ["W Shapes W12X26", "Concrete Beam 300 x 600", "HSS 6X6X.500"] },
        new("Views", BuiltInCategory.OST_Views, 58) { EmptyElementCount = 2, CreateName = ViewNames.GetPlanName },
        new("Walls", BuiltInCategory.OST_Walls, 412) { HasLevel = true, TypeNames = [.. WallConstructions.All.Select(static construction => construction.Name)], SelectType = WallConstructions.GetTypeIndex },
        new("Windows", BuiltInCategory.OST_Windows, 163) { HasLevel = true, TypeNames = ["Fixed 915 x 1220", "Casement 610 x 1220", OpeningLayout.SkylightType] }
    ];

    /// <summary>
    ///     Gets the category of the elements that the tree doesn't show.
    /// </summary>
    public static SampleCategory Hidden { get; } = new(string.Empty, BuiltInCategory.INVALID, 0);

    /// <summary>
    ///     Gets a value indicating whether the elements belong to no category of Revit.
    /// </summary>
    public bool IsHidden => Identifier is BuiltInCategory.INVALID;

    /// <summary>
    ///     Gets or initializes the number of the elements in the empty project.
    /// </summary>
    public int EmptyElementCount { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the elements are model elements, which belong to a level.
    /// </summary>
    public bool HasLevel { get; init; }

    /// <summary>
    ///     Gets or initializes the names of the types, or an empty list if the elements have no type.
    /// </summary>
    public IReadOnlyList<string> TypeNames { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the function that selects the type of an element by its index, or <see langword="null" /> if the first types are more frequent than the last ones.
    /// </summary>
    public Func<int, int>? SelectType { get; init; }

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
    public int GetTypeIndex(int index)
    {
        return SelectType?.Invoke(index) ?? (index % 3 == 0 ? 0 : index * 7 % 13 * TypeNames.Count / 13);
    }
}
