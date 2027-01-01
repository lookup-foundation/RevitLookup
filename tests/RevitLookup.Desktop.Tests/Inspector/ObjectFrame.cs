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

using RevitLookup.Desktop.BottomPanel.Profiler;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests.Inspector;

/// <summary>
///     Represents the content of the tree, the list, the details, the status bar, and the profiler in one frame.
/// </summary>
[UsedImplicitly(ImplicitUseKindFlags.Access, ImplicitUseTargetFlags.Members, Reason = "The equality of two frames")]
internal sealed record ObjectFrame
{
    /// <summary>
    ///     Gets the names in the breadcrumbs.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    ///     Gets the name of the marked row in the tree, or an empty text.
    /// </summary>
    public required string MarkedRow { get; init; }

    /// <summary>
    ///     Gets the number of all members in the menu with the kinds, or <see langword="null" /> if the menu shows none.
    /// </summary>
    public required int? MemberCount { get; init; }

    /// <summary>
    ///     Gets the number of the visible rows without a value.
    /// </summary>
    public required int UnreadRowCount { get; init; }

    /// <summary>
    ///     Gets the title and the names of the values in the details.
    /// </summary>
    public required string Details { get; init; }

    /// <summary>
    ///     Gets the text of the status bar.
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    ///     Gets the names and the times in the order of the profiler.
    /// </summary>
    public required string ProfiledMembers { get; init; }

    /// <summary>
    ///     Reads the content of a window.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="profiler">The open profiler.</param>
    /// <returns>The content.</returns>
    public static ObjectFrame Create(LookupWindow window, ProfilerViewModel profiler)
    {
        var details = window.Inspector.Details.Content;

        return new ObjectFrame
        {
            Path = string.Join(" › ", window.Inspector.Path.Select(step => step.Target.Name)),
            MarkedRow = window.Explorer.Tree.SelectedRows.SingleOrDefault()?.Name ?? string.Empty,
            MemberCount = window.Inspector.MemberList.Kinds[0].Count,
            UnreadRowCount = window.VisibleRows.Count(row => row.IsUnread),
            Details = details is null ? string.Empty : $"{details.Title}: {string.Join(", ", details.Values.Select(namedValue => namedValue.Name))}",
            Status = window.Inspector.CurrentStep!.Status,
            ProfiledMembers = string.Join(", ", profiler.Members.Select(member => $"{member.Name} {member.TimeText}"))
        };
    }
}
