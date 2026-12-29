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
///     Determines the outline of a room or a floor.
/// </summary>
internal enum PlanShape
{
    /// <summary>
    ///     A rectangle.
    /// </summary>
    Rectangle,

    /// <summary>
    ///     A rectangle without one corner.
    /// </summary>
    L,

    /// <summary>
    ///     A rectangle without two corners of the same side.
    /// </summary>
    T,

    /// <summary>
    ///     A rectangle with a recess in the middle of a side.
    /// </summary>
    U,

    /// <summary>
    ///     A rectangle with a semicircle at its end.
    /// </summary>
    Rounded
}
