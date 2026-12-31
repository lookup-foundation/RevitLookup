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

namespace RevitLookup.Contracts.Identifiers;

/// <summary>
///     Represents a value of <c>BuiltInParameter</c> or <c>BuiltInCategory</c>, or a <c>ForgeTypeId</c> of the Revit API.
/// </summary>
public sealed record ApiIdentifier
{
    /// <summary>
    ///     Gets or initializes the name in the class, for example <c>ALL_MODEL_MARK</c> or <c>Boolean.YesNo</c>.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the number of an enumeration value or the text of a <c>ForgeTypeId</c>, or <see langword="null" /> if Revit didn't return the text.
    /// </summary>
    public string? Value { get; init; }

    /// <summary>
    ///     Gets or initializes the name in the language of Revit, or <see langword="null" /> if Revit didn't return a name.
    /// </summary>
    public string? Label { get; init; }
}
