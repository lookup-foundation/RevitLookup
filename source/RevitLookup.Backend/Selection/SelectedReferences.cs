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

namespace RevitLookup.Backend.Selection;

/// <summary>
///     Represents selected parts of a model.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="Document">The document of the window that contains the selection.</param>
/// <param name="References">The references to the elements, their subelements, and their geometry.</param>
internal sealed record SelectedReferences<TDocument>(TDocument Document, IReadOnlyList<object> References) where TDocument : class;
