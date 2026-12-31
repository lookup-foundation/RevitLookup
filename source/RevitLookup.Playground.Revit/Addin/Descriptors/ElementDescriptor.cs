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

namespace RevitLookup.Descriptors.Elements;

/// <summary>
///     Names an element for the classes of the add-in that the emulator compiles.
/// </summary>
internal static class ElementDescriptor
{
    /// <summary>
    ///     Returns the name of an element without its ID.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The title of a view with its type, for example <c>Floor Plan: Level 1</c>, or the name of another element.</returns>
    public static string GetName(Element element)
    {
        return element is View view ? view.Title : element.Name;
    }
}
