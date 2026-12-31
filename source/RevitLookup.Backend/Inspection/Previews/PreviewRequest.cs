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

using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Backend.Inspection.Previews;

/// <summary>
///     Represents the document, the units, and the limits of a drawing.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="Document">The document of the object, or <see langword="null" /> if the object has none.</param>
/// <param name="DocumentId">The identifier of <paramref name="Document" />.</param>
/// <param name="Quantities">The converter to the units of the response.</param>
/// <param name="Limits">The request with the limits of an image.</param>
internal sealed record PreviewRequest<TDocument>(TDocument? Document, string? DocumentId, QuantityConverter<TDocument> Quantities, GetPreviewRequest Limits) where TDocument : class;
