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

using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Represents the data of the <see cref="InspectorViewModel.SelectionSending" /> event.
/// </summary>
/// <param name="objects">The elements and the geometry of the selected rows.</param>
internal sealed class SelectionSendingEventArgs(IReadOnlyList<InspectedObject> objects) : EventArgs
{
    /// <summary>
    ///     Gets the elements and the geometry of the selected rows.
    /// </summary>
    public IReadOnlyList<InspectedObject> Objects { get; } = objects;
}
