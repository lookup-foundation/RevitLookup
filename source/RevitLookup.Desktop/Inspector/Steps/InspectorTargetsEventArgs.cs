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
///     Represents the data of an event that opens the steps of the breadcrumbs.
/// </summary>
/// <param name="targets">The steps from the first object to the value.</param>
internal sealed class InspectorTargetsEventArgs(IReadOnlyList<InspectorTarget> targets) : EventArgs
{
    /// <summary>
    ///     Gets the steps from the first object to the value.
    /// </summary>
    public IReadOnlyList<InspectorTarget> Targets { get; } = targets;
}
