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

using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Contracts.Editing;

/// <summary>
///     Represents the changes of one transaction.
/// </summary>
public sealed record WriteMembersRequest
{
    /// <summary>
    ///     Gets or initializes the changes.
    /// </summary>
    public required IReadOnlyList<MemberChange> Changes { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of elements in <see cref="CollectionValue.FirstItems" />.
    /// </summary>
    public required int MaxItemCount { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of characters in the text of a value.
    /// </summary>
    public required int MaxTextLength { get; init; }
}
