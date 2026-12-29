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

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Adds the elements of a building with two levels to a document.
/// </summary>
internal static class SampleBuilding
{
    /// <summary>
    ///     The name of the type of the exterior walls.
    /// </summary>
    public const string BrickTypeName = "Exterior - Brick on CMU";

    /// <summary>
    ///     Adds two levels, two types of walls, four walls, a door without a type, and an element without a category.
    /// </summary>
    /// <param name="document">The document.</param>
    public static void AddTo(SampleDocument document)
    {
        document.Add(new SampleLevel { Id = 20, Name = "Roof", Category = "Levels", Elevation = 20 });
        document.Add(new SampleLevel { Id = 10, Name = "Ground floor", Category = "Levels", Elevation = 0 });
        document.Add(new SampleWallType { Id = 101, Name = BrickTypeName, Category = "Walls", IfcGuid = "3vB2YO$MX4xv5uCqZZG05x" });
        document.Add(new SampleWallType { Id = 102, Name = "Curtain Wall", Category = "Walls" });
        document.Add(CreateWall(204, 102, 20));
        document.Add(CreateWall(203, 101, 20));
        document.Add(CreateWall(202, 101, 10));
        document.Add(CreateWall(201, 101, 10));
        document.Add(new SampleElement { Id = 301, Name = "Door 1", Category = "Doors", LevelId = 10 });
        document.Add(new SampleElement { Id = 401, Name = "Project information" });

        document.Elements[201].Mark = "W-1";
        document.Elements[202].IfcGuid = "2O2Fr$t4X7Zf8NOew3FNr2";
        document.Elements[203].UniqueId = FakeRevitElements.CreateUniqueId(203);
    }

    private static SampleWall CreateWall(long elementId, long typeId, long levelId)
    {
        return new SampleWall
        {
            Id = elementId,
            Name = typeId == 101 ? BrickTypeName : "Curtain Wall",
            Category = "Walls",
            TypeId = typeId,
            LevelId = levelId
        };
    }
}
