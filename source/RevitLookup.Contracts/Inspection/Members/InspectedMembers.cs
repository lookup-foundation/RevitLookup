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
///     Represents the members of one object.
/// </summary>
public sealed record InspectedMembers
{
    /// <summary>
    ///     Gets or initializes the identifier of the object.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the members.
    /// </summary>
    public required IReadOnlyList<InspectedMember> Members { get; init; }
}
