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

using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Search;

namespace RevitLookup.Backend.Search;

/// <summary>
///     Finds the elements of the open documents.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The open objects of the client.</param>
/// <param name="describer">The describer of the found elements.</param>
/// <param name="documents">The documents of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="parameters">The parameters of the elements.</param>
internal sealed class RevitSearch<TDocument>(OpenObjects<TDocument> objects, ObjectDescriber<TDocument> describer, IRevitDocuments<TDocument> documents, IRevitElements<TDocument> elements, ElementParameters<TDocument> parameters) : ISearch where TDocument : class
{
    /// <inheritdoc />
    /// <remarks>The result contains no types of elements. A category, a class, or a level that the document doesn't contain has no elements.</remarks>
    public Task<FindElementsResult> FindAsync(FindElementsRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync(batch => Find(request, batch), cancellationToken);
    }

    private IEnumerable<FindElementsResult?> Find(FindElementsRequest request, ObjectBatch<TDocument> batch)
    {
        var document = request.DocumentId is { } documentId ? documents.FindDocument(documentId) : documents.ActiveDocument;

        if (document is null)
        {
            throw new ContractException(new DocumentClosedError());
        }

        if (request.Category is { } category && elements.FindCategoryName(document, category) is { } categoryName)
        {
            request = request with { Category = categoryName };
        }

        var filter = new SearchFilter<TDocument>(request, document, elements, parameters);
        var elementIds = elements.GetElementIds(document, request.Category, request.Class);
        yield return null;

        var matches = new List<long>();

        foreach (var elementId in elementIds)
        {
            documents.EnsureOpen(document);

            if (filter.IsMatch(elementId))
            {
                matches.Add(elementId);
            }

            yield return null;
        }

        var foundObjects = new List<InspectedObject>();

        foreach (var elementId in matches.Skip(request.Skip).Take(request.Take))
        {
            documents.EnsureOpen(document);

            if (elements.FindElement(document, elementId) is { } element)
            {
                var source = objects.CreateSource(element, document);
                foundObjects.Add(describer.Describe(batch.Add(source), source));
            }

            yield return null;
        }

        yield return new FindElementsResult
        {
            Objects = foundObjects,
            Skip = request.Skip,
            TotalCount = matches.Count
        };
    }
}
