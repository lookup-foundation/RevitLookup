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
///     Represents the elements that a transaction, an undo, or a redo changed.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="Document">The changed document.</param>
/// <param name="ElementIds">The IDs of the added, the modified, and the deleted elements.</param>
internal sealed record DocumentChangedEventArgs<TDocument>(TDocument Document, IReadOnlyCollection<long> ElementIds) where TDocument : class;
