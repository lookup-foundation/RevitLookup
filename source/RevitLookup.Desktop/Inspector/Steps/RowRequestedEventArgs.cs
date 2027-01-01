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

using RevitLookup.Desktop.Inspector.Rows;

namespace RevitLookup.Desktop.Inspector.Steps;

/// <summary>
///     Represents the data of the <see cref="InspectorStep.RowRequested" /> event.
/// </summary>
/// <param name="row">The row to which the list scrolls.</param>
internal sealed class RowRequestedEventArgs(InspectorRow row) : EventArgs
{
    /// <summary>
    ///     Gets the row to which the list scrolls.
    /// </summary>
    public InspectorRow Row { get; } = row;
}
