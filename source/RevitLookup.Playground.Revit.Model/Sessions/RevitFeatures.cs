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

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Contains the first version of Revit with each feature that Revit 2021 doesn't have.
/// </summary>
internal static class RevitFeatures
{
    /// <summary>
    ///     The version whose <c>Selection</c> selects references to faces and edges.
    /// </summary>
    public const int ReferenceSelection = 2023;

    /// <summary>
    ///     The version with the event <c>UIApplication.SelectionChanged</c>.
    /// </summary>
    public const int SelectionEvent = 2023;

    /// <summary>
    ///     The version with the dark theme and the event <c>UIApplication.ThemeChanged</c>.
    /// </summary>
    public const int Theme = 2024;

    /// <summary>
    ///     The version on .NET 8, which loads each add-in in a separate context and runs scripts.
    /// </summary>
    public const int Net8 = 2025;

    /// <summary>
    ///     The version on .NET 10.
    /// </summary>
    public const int Net10 = 2027;
}
