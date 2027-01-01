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
///     Represents a request for the values of members.
/// </summary>
public sealed record ReadMembersRequest
{
    /// <summary>
    ///     Gets or initializes the identifiers of the objects.
    /// </summary>
    public required IReadOnlyList<string> ObjectIds { get; init; }

    /// <summary>
    ///     Gets or initializes the paths from an object to its values, for example <c>WallType.Name</c>.
    /// </summary>
    /// <value>
    ///     Defaults to <see langword="null" />, which selects the members that an empty <see cref="MemberFilter" /> selects.
    /// </value>
    public IReadOnlyList<string>? MemberPaths { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of elements in <see cref="Values.CollectionValue.FirstItems" />.
    /// </summary>
    public required int MaxItemCount { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of characters in the text of a value.
    /// </summary>
    public required int MaxTextLength { get; init; }

    /// <summary>
    ///     Gets or initializes the time after which the response contains the remaining members without their values.
    /// </summary>
    public required int TimeLimitMilliseconds { get; init; }

    /// <summary>
    ///     Gets or initializes the units of the quantities.
    /// </summary>
    /// <value>
    ///     Defaults to <see cref="QuantityUnitSystem.Project" />.
    /// </value>
    public QuantityUnitSystem Units { get; init; }
}
