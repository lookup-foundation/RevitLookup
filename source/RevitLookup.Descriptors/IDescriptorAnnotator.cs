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

namespace RevitLookup.Descriptors;

/// <summary>
///     Defines a contract that describes an object with a short and a long text.
/// </summary>
internal interface IDescriptorAnnotator
{
    /// <summary>
    ///     Gets the text that distinguishes the object from its neighbors in a tree, for example the mark of a door.
    /// </summary>
    /// <value><see langword="null" /> or an empty string if the object has no such text.</value>
    /// <remarks>
    ///     A tree reads the text of each visible row.
    ///     An implementation reads only the values of the object, without a search in the document.
    /// </remarks>
    string? RowText { get; }

    /// <summary>
    ///     Gets the explanation of the object, for example what a rule of the performance adviser checks.
    /// </summary>
    /// <value><see langword="null" /> or an empty string if the object has no explanation.</value>
    string? Summary { get; }
}
