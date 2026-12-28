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

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Represents the box of an element in the coordinates of the building, in meters.
/// </summary>
/// <param name="X">The left side in the plan.</param>
/// <param name="Y">The bottom side in the plan.</param>
/// <param name="Width">The size along the X axis.</param>
/// <param name="Depth">The size along the Y axis.</param>
/// <param name="Bottom">The elevation of the lower side.</param>
/// <param name="Height">The size along the Z axis.</param>
internal readonly record struct Footprint(double X, double Y, double Width, double Depth, double Bottom, double Height)
{
    /// <summary>
    ///     Gets a value indicating whether the longer side is parallel to the X axis.
    /// </summary>
    public bool IsHorizontal => Width >= Depth;
}
