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

namespace RevitLookup.Desktop.Inspector.Details.NamedValues;

/// <summary>
///     Represents a value that the details show beside its name.
/// </summary>
internal sealed record NamedValue
{
    /// <summary>
    ///     Gets the name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the text of the value, or <see langword="null" /> if Revit hasn't returned it.
    /// </summary>
    public required string? Text { get; init; }

    /// <summary>
    ///     Gets the text with all digits, or <see langword="null" /> if <see cref="Text" /> contains no rounded number.
    /// </summary>
    public string? CompleteText { get; init; }
}
