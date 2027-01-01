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

namespace RevitLookup.Desktop.BottomPanel.Profiler;

/// <summary>
///     Specifies the column that determines the order of the profiler.
/// </summary>
internal enum ProfilerColumn
{
    /// <summary>
    ///     The name of the member.
    /// </summary>
    Member,

    /// <summary>
    ///     The part of the total time, which has the same order as <see cref="Time" />.
    /// </summary>
    TotalTimeFraction,

    /// <summary>
    ///     The time of the evaluation.
    /// </summary>
    Time,

    /// <summary>
    ///     The memory that the evaluation allocated.
    /// </summary>
    AllocatedSize
}
