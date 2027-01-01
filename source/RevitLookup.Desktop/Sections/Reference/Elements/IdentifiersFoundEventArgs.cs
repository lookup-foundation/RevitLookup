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

namespace RevitLookup.Desktop.Sections.Reference.Elements;

/// <summary>
///     Represents the data of the <see cref="ElementsViewModel.IdentifiersFound" /> event.
/// </summary>
/// <param name="objectIds">The identifiers of the objects.</param>
internal sealed class IdentifiersFoundEventArgs(IReadOnlyList<string> objectIds) : EventArgs
{
    /// <summary>
    ///     Gets the identifiers of the objects.
    /// </summary>
    /// <remarks>The recipient of the event is the first owner of the objects.</remarks>
    public IReadOnlyList<string> ObjectIds { get; } = objectIds;
}
