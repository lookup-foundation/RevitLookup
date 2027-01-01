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

namespace RevitLookup.Playground.Revit.Model.Documents;

/// <summary>
///     Determines the number of the model elements in the sample document.
/// </summary>
internal enum ModelSize
{
    /// <summary>
    ///     A project without model elements: two levels, their views, and materials.
    /// </summary>
    Empty,

    /// <summary>
    ///     A project of an office building.
    /// </summary>
    Medium,

    /// <summary>
    ///     A project that repeats the model elements of the office building.
    /// </summary>
    Large
}
