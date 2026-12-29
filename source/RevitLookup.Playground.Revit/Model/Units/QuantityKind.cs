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

namespace RevitLookup.Playground.Revit.Model.Units;

/// <summary>
///     Determines what a number of the emulated Revit measures.
/// </summary>
internal enum QuantityKind
{
    /// <summary>
    ///     The number is a length. Its internal unit is the foot.
    /// </summary>
    Length,

    /// <summary>
    ///     The number is an area. Its internal unit is the square foot.
    /// </summary>
    Area,

    /// <summary>
    ///     The number is a volume. Its internal unit is the cubic foot.
    /// </summary>
    Volume,

    /// <summary>
    ///     The number is an angle. Its internal unit is the radian.
    /// </summary>
    Angle
}
