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
///     Represents the data of the event that a person opens a value.
/// </summary>
/// <param name="targets">The value, or the object of a set and its value.</param>
/// <param name="isNewWindow">A value indicating whether the value opens in a new window.</param>
internal sealed class TargetOpenedEventArgs(IReadOnlyList<InspectorTarget> targets, bool isNewWindow) : EventArgs
{
    /// <summary>
    ///     Gets the next steps of the breadcrumbs. The last of them is the value.
    /// </summary>
    public IReadOnlyList<InspectorTarget> Targets { get; } = targets;

    /// <summary>
    ///     Gets a value indicating whether the value opens in a new window.
    /// </summary>
    public bool IsNewWindow { get; } = isNewWindow;
}
