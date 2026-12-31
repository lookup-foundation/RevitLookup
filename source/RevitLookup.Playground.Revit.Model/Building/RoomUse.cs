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

namespace RevitLookup.Playground.Revit.Model.Building;

/// <summary>
///     Represents the use of a room with the sizes that it requires, in meters.
/// </summary>
/// <param name="Name">The name of the rooms.</param>
internal sealed record RoomUse(string Name)
{
    /// <summary>
    ///     Gets or initializes the smallest and the largest size along the building.
    /// </summary>
    public required (double Minimum, double Maximum) Width { get; init; }

    /// <summary>
    ///     Gets or initializes the smallest and the largest size across the building.
    /// </summary>
    public required (double Minimum, double Maximum) Depth { get; init; }
}
