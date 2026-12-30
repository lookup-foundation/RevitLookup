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

namespace RevitLookup.Contracts.Sessions;

/// <summary>
///     Represents the state of Revit at one moment.
/// </summary>
public sealed record SessionState
{
    /// <summary>
    ///     Gets or initializes the open documents.
    /// </summary>
    public required IReadOnlyList<OpenDocument> Documents { get; init; }

    /// <summary>
    ///     Gets or initializes the reason for the wait of the requests, or <see langword="null" /> if Revit processes them.
    /// </summary>
    public WaitReason? WaitReason { get; init; }

    /// <summary>
    ///     Gets or initializes the theme of Revit, or <see langword="null" /> if Revit doesn't have the capability <see cref="RevitCapability.Theme" />.
    /// </summary>
    public RevitTheme? Theme { get; init; }

    /// <summary>
    ///     Gets or initializes the color behind the model in the views of Revit in the form <c>#RRGGBB</c>.
    /// </summary>
    public required string BackgroundColor { get; init; }
}
