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

namespace RevitLookup.Contracts.Events;

/// <summary>
///     Represents an event that Revit raised.
/// </summary>
public sealed record RecordedEvent
{
    /// <summary>
    ///     Gets or initializes the full name of the event.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the time of the event.
    /// </summary>
    public required DateTimeOffset RaisedAt { get; init; }

    /// <summary>
    ///     Gets or initializes the identifier of the arguments, which open as any other object.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the method of an add-in that caused the event, or <see langword="null" /> if the call stack contains none.
    /// </summary>
    public string? CalledFrom { get; init; }
}
