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

using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Contracts.Scripts;

/// <summary>
///     Represents an object that <see cref="ObjectOutput" /> contains.
/// </summary>
public sealed record DumpedObject
{
    /// <summary>
    ///     Gets or initializes the path that opens the object, or <see langword="null" /> if only the script has the object.
    /// </summary>
    public string? Path { get; init; }

    /// <summary>
    ///     Gets or initializes the members with their values.
    /// </summary>
    /// <value>The members that the script selected in the order of their paths, or the first members of the object.</value>
    public required IReadOnlyList<InspectedMember> Members { get; init; }

    /// <summary>
    ///     Gets or initializes the number of the members before the limit.
    /// </summary>
    public required int MemberCount { get; init; }
}
