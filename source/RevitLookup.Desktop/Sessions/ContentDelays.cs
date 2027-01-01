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

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Contains the delays of the content that the window reads from Revit.
/// </summary>
internal static class ContentDelays
{
    /// <summary>
    ///     The time in which the window shows the previous content while Revit reads the next one.
    /// </summary>
    /// <remarks>
    ///     The bars in place of the unread values appear after the same time. It also passes between two updates of an incomplete content.
    ///     The applications of JetBrains show a progress after <see href="https://github.com/JetBrains/intellij-community/blob/master/platform/analysis-impl/src/com/intellij/openapi/progress/util/ProgressIndicatorWithDelayedPresentation.java">300 milliseconds</see> (<c>DEFAULT_PROGRESS_DIALOG_POSTPONE_TIME_MILLIS</c>).
    /// </remarks>
    public static readonly TimeSpan Replacement = TimeSpan.FromMilliseconds(300);

    /// <summary>
    ///     The time between the selection of a row and the request of its data.
    /// </summary>
    /// <remarks>
    ///     The time is longer than the pause between two repetitions of a pressed key, which is about <see href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfow">33 milliseconds</see> at the fastest setting of Windows.
    ///     It is half of the <see href="https://web.dev/articles/rail">100 milliseconds</see> in which a person perceives a response as immediate.
    /// </remarks>
    public static readonly TimeSpan Request = TimeSpan.FromMilliseconds(50);
}
