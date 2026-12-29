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

namespace RevitLookup.Contracts.Inspection.Members;

/// <summary>
///     Represents a parameter of a method.
/// </summary>
public sealed record MemberParameter
{
    /// <summary>
    ///     Gets or initializes the name of the parameter.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the full name of the type.
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    ///     Gets or initializes the text of the default value, or <see langword="null" /> if the parameter has none.
    /// </summary>
    public string? DefaultValue { get; init; }

    /// <summary>
    ///     Gets or initializes the names that the parameter or an item of its collection accepts, or <see langword="null" /> if the type of neither is an enumeration.
    /// </summary>
    /// <remarks>An empty list means that no text describes a value of the type.</remarks>
    public IReadOnlyList<string>? Options { get; init; }
}
