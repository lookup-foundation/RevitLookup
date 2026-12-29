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

using RevitLookup.Backend.Inspection.Elements;

namespace RevitLookup.Backend.Tree;

/// <summary>
///     Represents an element of <see cref="ElementIndex{TDocument}" />.
/// </summary>
/// <param name="properties">The properties that group the element.</param>
internal sealed class ElementEntry(ElementProperties properties)
{
    /// <summary>
    ///     Gets the properties that group the element.
    /// </summary>
    public ElementProperties Properties => properties;

    /// <summary>
    ///     Gets or sets the name of the element, or <see langword="null" /> if the index didn't read it.
    /// </summary>
    public string? Name { get; set; }
}
