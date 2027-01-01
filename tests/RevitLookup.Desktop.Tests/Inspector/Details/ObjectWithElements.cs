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

using Autodesk.Revit.DB;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

/// <summary>
///     Represents an object of the emulated Revit whose adjacent members return elements.
/// </summary>
/// <param name="elements">The first four elements are the values of the members.</param>
internal sealed class ObjectWithElements(IReadOnlyList<SampleElement> elements)
{
    /// <summary>
    ///     Gets the first element.
    /// </summary>
    public Element Element1 => elements[0].Object;

    /// <summary>
    ///     Gets the second element.
    /// </summary>
    public Element Element2 => elements[1].Object;

    /// <summary>
    ///     Gets the third element.
    /// </summary>
    public Element Element3 => elements[2].Object;

    /// <summary>
    ///     Gets the fourth element.
    /// </summary>
    public Element Element4 => elements[3].Object;
}
