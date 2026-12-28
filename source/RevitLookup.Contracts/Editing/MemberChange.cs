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

namespace RevitLookup.Contracts.Editing;

/// <summary>
///     Represents a new value of a parameter or a property.
/// </summary>
public sealed record MemberChange
{
    /// <summary>
    ///     Gets or initializes the identifier of the object.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the path from the object to the member, for example <c>Parameters["Mark"]</c>.
    /// </summary>
    public required string MemberPath { get; init; }

    /// <summary>
    ///     Gets or initializes the text of the new value in the units of the project.
    /// </summary>
    public required string Value { get; init; }
}
