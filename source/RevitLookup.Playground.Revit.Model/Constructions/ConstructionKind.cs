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

namespace RevitLookup.Playground.Revit.Model.Constructions;

/// <summary>
///     Determines the structure of a wall type. The names are the ones of <c>WallKind</c> in the Revit API.
/// </summary>
internal enum ConstructionKind
{
    /// <summary>
    ///     A wall or a floor with layers.
    /// </summary>
    Basic,

    /// <summary>
    ///     A wall of panels and mullions.
    /// </summary>
    Curtain,

    /// <summary>
    ///     A wall that consists of other walls, one over the other.
    /// </summary>
    Stacked
}
