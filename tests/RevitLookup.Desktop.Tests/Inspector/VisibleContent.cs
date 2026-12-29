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

namespace RevitLookup.Desktop.Tests.Inspector;

/// <summary>
///     Represents the content of a window at a moment.
/// </summary>
internal sealed record VisibleContent
{
    /// <summary>
    ///     Gets the last name in the breadcrumbs.
    /// </summary>
    public required string Step { get; init; }

    /// <summary>
    ///     Gets the number of the rows in the list.
    /// </summary>
    public required int RowCount { get; init; }

    /// <summary>
    ///     Gets the text of the status.
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    ///     Gets the counter of the filter with all members, or <see langword="null" /> if the filter shows none.
    /// </summary>
    public required int? MemberCount { get; init; }

    /// <summary>
    ///     Gets the title of the details pane, or <see langword="null" /> for an empty pane.
    /// </summary>
    public required string? DetailsTitle { get; init; }

    /// <summary>
    ///     Gets the number of the rows in the profiler.
    /// </summary>
    public required int ProfiledMemberCount { get; init; }

    /// <summary>
    ///     Gets a value indicating whether each part of the window has a content.
    /// </summary>
    public bool IsComplete => RowCount > 0 && Status.Length > 0 && MemberCount > 0 && DetailsTitle is not null && ProfiledMemberCount > 0;
}
