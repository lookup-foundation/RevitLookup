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

using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Search;
using RevitLookup.Inspection.Elements;
using RevitLookup.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Search;

/// <summary>
///     Finds the elements of the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="queue">The queue of the requests.</param>
/// <param name="objects">The open objects.</param>
internal sealed class EmulatedSearch(EmulatedRevit revit, RevitQueue queue, OpenObjects<Document> objects) : ISearch
{
    /// <inheritdoc />
    public Task<FindElementsResult> FindAsync(FindElementsRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var document = (request.DocumentId is { } documentId ? revit.Session.FindDocument(documentId) : revit.Session.Document) ?? throw new ContractException(new DocumentClosedError());
            var conditions = request.Conditions.Select(CreateFilter).ToList();

            if (request.Parameter is { } parameter)
            {
                var findParameter = RevitParameters.CreateSearch(parameter);
                conditions.Insert(0, element => findParameter.Invoke(element) is not null);
            }

            var elements = document.Elements.Where(element => IsMatch(element, request) && conditions.TrueForAll(condition => condition.Invoke(element.Object))).ToArray();

            return new FindElementsResult
            {
                Objects = elements.Skip(request.Skip).Take(request.Take).Select(Describe).ToArray(),
                Skip = request.Skip,
                TotalCount = elements.Length
            };
        }, cancellationToken);
    }

    private InspectedObject Describe(SampleElement element)
    {
        var source = objects.CreateSource(element.Object, element.Document.Object);

        return objects.Describe(objects.Registry.Add(source), source);
    }

    private static bool IsMatch(SampleElement element, FindElementsRequest request)
    {
        return (request.Text is null || element.Title.Contains(request.Text, StringComparison.OrdinalIgnoreCase))
               && (request.Category is null || element.Category.Name.Equals(request.Category, StringComparison.OrdinalIgnoreCase) || element.Category.Identifier.ToString().Equals(request.Category, StringComparison.OrdinalIgnoreCase))
               && (request.Level is null || string.Equals(element.Level?.Name, request.Level, StringComparison.OrdinalIgnoreCase))
               && (request.Class is null || IsInstance(element.Object, request.Class));
    }

    private static bool IsInstance(Element element, string className)
    {
        return new ObjectType(element.GetType(), IsStatic: false).GetHierarchy().Any(type => type.IsNamed(className));
    }

    private static Func<Element, bool> CreateFilter(string text)
    {
        if (!ParameterCondition.TryParse(text, out var condition))
        {
            throw new ContractException(new NotFoundError { MissingPart = text });
        }

        var findParameter = RevitParameters.CreateSearch(condition.ParameterName);

        return element => (findParameter.Invoke(element) is { } parameter ? RevitValues.ReadParameter(parameter) : null) switch
        {
            null => false,
            { Number: { } number } value => condition.IsMet(number, value.Accuracy),
            { Text: var valueText } => condition.IsMet(valueText)
        };
    }
}
