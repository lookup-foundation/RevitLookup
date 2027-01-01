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

namespace RevitLookup.Desktop.Inspector.Steps;

/// <summary>
///     Specifies whether the window shows a step and whether Revit reads its content.
/// </summary>
internal enum StepState
{
    /// <summary>
    ///     The window shows another step.
    /// </summary>
    Closed,

    /// <summary>
    ///     Revit reads the step before the window shows it.
    /// </summary>
    Preparing,

    /// <summary>
    ///     The window shows the step, and Revit reads it.
    /// </summary>
    Open,

    /// <summary>
    ///     The window shows the step, and Revit processes only other requests.
    /// </summary>
    Paused,

    /// <summary>
    ///     The window shows the step until the next one has its first content. The step ignores the commands of a person.
    /// </summary>
    Replaced
}
