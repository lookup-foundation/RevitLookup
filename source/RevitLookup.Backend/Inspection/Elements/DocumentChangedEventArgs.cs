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

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Represents the data of the <see cref="IRevitElements{TDocument}.DocumentChanged" /> event.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="document">The changed document.</param>
/// <param name="elementIds">The IDs of the changed elements.</param>
internal sealed class DocumentChangedEventArgs<TDocument>(TDocument document, IReadOnlyCollection<long> elementIds) : EventArgs where TDocument : class
{
    /// <summary>
    ///     Gets the changed document.
    /// </summary>
    public TDocument Document { get; } = document;

    /// <summary>
    ///     Gets the IDs of the elements that the transaction, the undo, or the redo added, modified, or deleted.
    /// </summary>
    public IReadOnlyCollection<long> ElementIds { get; } = elementIds;
}
