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
    ///     Gets or initializes the kind of the argument, or of one item if <see cref="IsCollection" /> is <see langword="true" />.
    /// </summary>
    public required ArgumentKind Kind { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the parameter accepts several values with commas between them, for example <c>1001, 1002</c>.
    /// </summary>
    /// <remarks>A value with commas has parentheses, for example <c>(0, 0, 1), (1, 0, 0)</c>.</remarks>
    public bool IsCollection { get; init; }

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
    ///     Gets or initializes the texts that the parameter or an item of its collection accepts, or <see langword="null" /> if <see cref="Kind" /> is neither <see cref="ArgumentKind.Enum" /> nor <see cref="ArgumentKind.Boolean" />.
    /// </summary>
    public IReadOnlyList<string>? Options { get; init; }
}
