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

using System.Globalization;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Represents a member or an index in a path.
/// </summary>
/// <param name="Text">The part as it's written in the path.</param>
/// <param name="Name">The name of the member, the key, or the number.</param>
/// <param name="End">The position after the part in the path.</param>
internal sealed record PathPart(string Text, string Name, int End)
{
    /// <summary>
    ///     Gets a value indicating whether the part selects an item of a collection.
    /// </summary>
    public bool IsIndex { get; init; }

    /// <summary>
    ///     Gets the number of the item, or <see langword="null" /> if the part contains a key.
    /// </summary>
    public int? Index => IsIndex && !Text.StartsWith("[\"", StringComparison.Ordinal) && int.TryParse(Name, NumberStyles.None, CultureInfo.InvariantCulture, out var index) ? index : null;

    /// <summary>
    ///     Gets the ID of an element after its document, or <see langword="null" /> if the part contains a name.
    /// </summary>
    public long? ElementId => !IsIndex && long.TryParse(Name, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
}
