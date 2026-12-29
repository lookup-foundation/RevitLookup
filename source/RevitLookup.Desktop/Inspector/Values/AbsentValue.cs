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

using LookupFoundation.UI.Avalonia.Inspection;

namespace RevitLookup.Desktop.Inspector.Values;

/// <summary>
///     Represents a special value without an object, for example an empty collection or a disabled member.
/// </summary>
internal sealed record AbsentValue : FormattedValue
{
    /// <summary>
    ///     Gets the text in place of the name of an object.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the value in the notation of the API or the reason of the special value, or <see langword="null" />.
    /// </summary>
    public string? Detail { get; init; }

    /// <inheritdoc />
    public override string Text => Name;
}
