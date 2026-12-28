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

using RevitLookup.Desktop.Profiler;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests.Inspector;

/// <summary>
///     Represents the content of the list, the status bar, and the profiler in one frame.
/// </summary>
/// <param name="Step">The last name in the breadcrumbs.</param>
/// <param name="UnreadRowCount">The number of the visible rows without a value.</param>
/// <param name="Status">The text of the status bar.</param>
/// <param name="ProfiledMembers">The names and the times in the order of the profiler.</param>
internal sealed record ObjectFrame(string Step, int UnreadRowCount, string Status, string ProfiledMembers)
{
    /// <summary>
    ///     Reads the content of a window.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="profiler">The open profiler.</param>
    /// <returns>The content.</returns>
    public static ObjectFrame Create(MainWindow window, ProfilerViewModel profiler)
    {
        var step = window.Inspector.CurrentStep!;

        return new ObjectFrame(step.Target.Name, window.VisibleRows.Count(row => row.IsUnread), step.Status, string.Join(", ", profiler.Members.Select(member => $"{member.Name} {member.TimeText}")));
    }
}
