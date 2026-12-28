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
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Model.Geometry;

namespace RevitLookup.Playground.Model.Building;

/// <summary>
///     Places the furniture, the equipment, the panels of the facade, and the other loaded families.
/// </summary>
internal static class FamilyLayout
{
    /// <summary>
    ///     The distance between two mullions of the facade in meters.
    /// </summary>
    private const double PanelPitch = 1.5;

    private const double PanelThickness = 0.05;

    /// <summary>
    ///     The width of a cabinet of the counters in meters.
    /// </summary>
    private const double CabinetWidth = 0.6;

    /// <summary>
    ///     Creates the geometry of an instance.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <param name="random">The generator of the instance.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(SampleElement instance, Randomizer random)
    {
        var index = instance.Index;
        var elevation = instance.Level!.ElevationMeters;
        if (instance.Category.Name == "Curtain Panels")
        {
            return CreatePanel(index, elevation, random);
        }

        var (region, bottom, height) = GetBody(instance.Name, random);
        var (first, second) = BuildingLayout.GetPosition(index);
        var (corner, quarterTurns) = instance.Category.Name switch
        {
            "Lighting Fixtures" => (new PlanPoint(1.2 + 2.4 * (index % 17), 1.5 + 3 * (index / 17 % 8)), 0),
            "Parking" => (new PlanPoint(2.7 * (index % 15), index / 15 % 2 == 0 ? 0.5 : 17.5), 0),
            "Planting" => (new PlanPoint(-10 + first * 62, (index % 2 == 0 ? -9 : 27) + second * 6), 0),
            _ => (new PlanPoint(BuildingLayout.Snap(0.5 + first * (BuildingLayout.Width - 4)), BuildingLayout.Snap(0.5 + second * (BuildingLayout.Depth - 4))), index % 2)
        };

        // A turn moves the region to the negative side of the X axis
        var depth = region.Outline.Max(static curve => curve.Points.Max(static point => point.Y));

        return Create(region.Move(new PlanMotion(quarterTurns, corner.X + quarterTurns * depth, corner.Y)), elevation + bottom, height, quarterTurns);
    }

    /// <summary>
    ///     Returns the plan of a type, its distance from the level, and its height.
    /// </summary>
    /// <remarks>
    ///     The names of the types contain some of the sizes.
    ///     The other sizes follow the <see href="https://www.access-board.gov/ada/">ADA standards</see>, the <see href="https://www.kraftmaid.com/kraftmaid/kitchen-cabinet-sizes">sizes of KraftMaid cabinets</see>, and the data sheets of common products.
    /// </remarks>
    private static (PlanRegion Region, double Bottom, double Height) GetBody(string typeName, Randomizer random)
    {
        return typeName switch
        {
            "Base Cabinet - 600" => (PlanRegion.CreateRectangle(CabinetWidth, 0.61), 0, 0.876),
            "Upper Cabinet - 600" => (PlanRegion.CreateRectangle(CabinetWidth, 0.305), 1.372, 0.762),
            "Counter Top" => (PlanRegion.CreateRectangle(CabinetWidth * random.Int(2, 5), 0.648), 0.876, 0.038),
            "Vanity Counter" => (PlanRegion.CreateRectangle(CabinetWidth * random.Int(2, 5), 0.648), 0.827, 0.038),
            // A wall plate of 2.75 x 4.5 inches at a height of 15 to 48 inches
            "Duplex Receptacle" or "Data Device" => (PlanRegion.CreateRectangle(0.07, 0.004), random.Length(0.4, 1.1), 0.114),
            "Floor Box" => (PlanRegion.CreateRectangle(0.114, 0.114), 0, 0.004),
            "Task Chair" => (PlanRegion.CreateRectangle(0.719, 0.698), 0, 0.933),
            "Desk 1525 x 762" => (PlanRegion.CreateRectangle(1.525, 0.762), 0, 0.762),
            "Table Round 1220" => (CreateCircle(1.22), 0, 0.762),
            "Sofa 2130" => (PlanRegion.CreateRectangle(2.13, 0.9), 0, 0.9),
            "Shelving 915 x 2134" => (PlanRegion.CreateRectangle(0.915, 0.305), 0, 2.134),
            // The bearing of 4 inches on both sides of a door
            "Opening Lintel" => (PlanRegion.CreateRectangle(random.ArrayElement([0.8, 0.9, 1.8]) + 2 * 0.102, 0.194), 2.1, 0.194),
            "Grab Bar" => (PlanRegion.CreateRectangle(random.ArrayElement([0.915, 1.065]), 0.03), 0.85, 0.03),
            "Coat Hook" => (PlanRegion.CreateRectangle(0.05, 0.05), 1.17, 0.05),
            "Downlight 150" => (CreateCircle(0.15), 2.8, 0.1),
            "Troffer 600 x 1200" => (PlanRegion.CreateRectangle(0.6, 1.2), 2.8, 0.1),
            "Pendant 480" => (CreateCircle(0.48), 2.8, 0.1),
            "Exit Sign" => (PlanRegion.CreateRectangle(0.295, 0.041), 2.4, 0.183),
            "Parking Space 2.7 x 5.4" => (PlanRegion.CreateRectangle(2.7, 5.4), 0, 0.05),
            "Accessible Space" => (PlanRegion.CreateRectangle(2.44, 5.4), 0, 0.05),
            "Red Maple 9 m" => (CreateCircle(2.5), 0, 9),
            "Boxwood 0.9 m" => (CreateCircle(0.9), 0, 0.9),
            "Honey Locust 7.6 m" => (CreateCircle(2.5), 0, 7.6),
            // The rim of the toilet has the height of 17 inches
            "Toilet Commercial Wall 3D" => (PlanRegion.CreateRectangle(0.356, 0.66), 0.049, 0.381),
            "Sink Wall 510 x 455" => (PlanRegion.CreateRectangle(0.51, 0.455), 0.665, 0.2),
            "Urinal Wall 3D" => (PlanRegion.CreateRectangle(0.356, 0.345), 0.43, 0.66),
            "Elevator 1600 kg" => (PlanRegion.CreateRectangle(2.03, 1.37), 0, 2.3),
            "Fire Extinguisher" => (PlanRegion.CreateRectangle(0.197, 0.127), 0.7, 0.508),
            "Bike Rack" => (PlanRegion.CreateRectangle(0.365, 0.06), 0, 0.914),
            _ => throw new ArgumentOutOfRangeException(nameof(typeName), typeName, message: null)
        };
    }

    private static ElementGeometry CreatePanel(int index, double elevation, Randomizer random)
    {
        var side = index % 4;
        var length = side % 2 == 0 ? BuildingLayout.Width : BuildingLayout.Depth;
        var position = PanelPitch * (index / 4 % (int)(length / PanelPitch));
        var bottom = elevation + index / 112 % 2 * PanelPitch;
        var region = PlanRegion.CreateRectangle(random.Length(0.9, PanelPitch), PanelThickness);

        // The thickness of a panel follows the turn of its side
        var motion = side switch
        {
            0 => new PlanMotion(0, position, 0),
            1 => new PlanMotion(1, BuildingLayout.Width, position),
            2 => new PlanMotion(2, BuildingLayout.Width - position, BuildingLayout.Depth),
            _ => new PlanMotion(3, 0, BuildingLayout.Depth - position)
        };

        return Create(region.Move(motion), bottom, random.Length(0.9, PanelPitch), side);
    }

    private static ElementGeometry Create(PlanRegion region, double bottom, double height, int quarterTurns)
    {
        var geometry = ElementGeometry.Create(new SampleSolid(region, SolidFrame.CreateHorizontal(bottom), height));

        return geometry with { Position = geometry.Box.Center with { Z = bottom }, QuarterTurns = quarterTurns };
    }

    private static PlanRegion CreateCircle(double diameter)
    {
        return PlanRegion.CreateCircle(diameter).Move(new PlanMotion(0, diameter / 2, diameter / 2));
    }
}
