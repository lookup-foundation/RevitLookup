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

namespace RevitLookup.Desktop.BottomPanel.Events.Arguments;

/// <summary>
///     Represents the visible arguments of an event.
/// </summary>
/// <param name="Row">The event.</param>
/// <param name="Items">The items of all collections, or <see langword="null" /> while Revit reads them.</param>
/// <param name="Members">The members of the arguments.</param>
internal sealed record EventContent(EventRow Row, IReadOnlyList<InspectedMember>? Items, IReadOnlyList<EventMember> Members)
{
    /// <summary>
    ///     Gets the reason why Revit can't return the items, or <see langword="null" />.
    /// </summary>
    public string? ItemsFailure { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the arguments don't describe the event.
    /// </summary>
    public bool IsEmpty => Row is { HasMembers: false, Failure: null };
}
