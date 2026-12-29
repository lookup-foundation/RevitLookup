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
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Building;

/// <summary>
///     Places the rooms between the facade and the corridor, one in each bay.
/// </summary>
/// <remarks>
///     The sizes follow the <see href="https://dgs.virginia.gov/globalassets/business-units/bcom/documents/deb-notices/2009-05-01-deb-notice-050109-guidelines-for-space-planning.pdf">guidelines for office space planning</see> of Virginia,
///     the <see href="https://docs.gato.txst.edu/141275/3-03_Academic-Building-Interior-Space-Square-Footage-Standards.pdf">construction standards</see> of Texas State University,
///     and the <see href="https://www.access-board.gov/ada/chapter/ch06/">ADA standards</see> for restrooms.
/// </remarks>
internal static class RoomLayout
{
    private const int BayCount = 7;
    private const double BandDepth = 8;

    /// <summary>
    ///     The smallest width of a part of a room.
    /// </summary>
    /// <remarks>The International Building Code requires 44 inches for a corridor.</remarks>
    private const double MinimumPart = 1.2;

    private static readonly PlanShape[] Shapes = [PlanShape.Rectangle, PlanShape.L, PlanShape.T, PlanShape.U];

    private static readonly RoomUse[] Uses =
    [
        // From 10 x 12 ft to 14 x 14 ft
        new("Office") { Width = (3.1, 4.3), Depth = (3.7, 4.6) },
        // 25 sq ft for each of 6 to 10 people, and 15 sq ft for each of the next ones
        new("Meeting") { Width = (3.7, 6), Depth = (4, 6.2) },
        // 8 ft and wider
        new("Corridor") { Width = (2.5, 3), Depth = (6, BandDepth) },
        // From 12 x 12 ft for 5 visitors, and 10 sq ft for each of the next ones
        new("Lobby") { Width = (3.7, 6), Depth = (3.7, 7.6) },
        // From 70 to 120 sq ft
        new("Storage") { Width = (1.9, 3), Depth = (3.5, 3.7) },
        // An accessible compartment of 60 x 59 in with a turning space of 60 in, and up to four compartments of 36 in
        new("Restroom") { Width = (3.1, 4.3), Depth = (2.5, 5.2) },
        // 15 sq ft for each of 6 to 20 seats
        new("Kitchen") { Width = (2.8, 4.6), Depth = (3, 6) }
    ];

    /// <summary>
    ///     Returns the name of a room without its number.
    /// </summary>
    /// <param name="index">The index of the room.</param>
    /// <returns>The use of the room.</returns>
    public static string GetName(int index)
    {
        return Uses[index % Uses.Length].Name;
    }

    /// <summary>
    ///     Creates the geometry of a room.
    /// </summary>
    /// <param name="room">The room.</param>
    /// <param name="random">The generator of the room.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(SampleRoom room, Randomizer random)
    {
        var use = Uses[room.Index % Uses.Length];
        var width = random.Length(use.Width.Minimum, use.Width.Maximum);
        var depth = random.Length(use.Depth.Minimum, use.Depth.Maximum);
        var height = random.Length(2.4, 3.6);
        var outline = PlanOutline.Create(random.ArrayElement(Shapes), width, depth, MinimumPart, random);

        // The complete side of the room is on the facade
        var left = BuildingLayout.Bay * (room.Index % BayCount);
        var motion = room.Index / BayCount % 2 == 0 ? new PlanMotion(0, left, 0) : new PlanMotion(Math.PI, left + width, BuildingLayout.Depth);
        var frame = SolidFrame.CreateHorizontal(room.Level!.ElevationMeters);

        return ElementGeometry.Create(new SampleSolid(outline.Region.Move(motion), frame, height)) with
        {
            Position = frame.Place(motion.Apply(new PlanPoint(outline.BaseWidth / 2, outline.BaseDepth / 2)))
        };
    }
}
