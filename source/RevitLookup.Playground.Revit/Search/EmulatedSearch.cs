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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Search;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Search;

/// <summary>
///     Finds the elements of the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="queue">The queue of the requests.</param>
/// <param name="objects">The open objects.</param>
/// <param name="reader">The reader of the objects.</param>
internal sealed class EmulatedSearch(EmulatedRevit revit, RequestQueue queue, OpenObjects objects, ObjectReader reader) : ISearch
{
    /// <inheritdoc />
    public Task<FindElementsResult> FindAsync(FindElementsRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var document = (request.DocumentId is { } documentId ? revit.Session.FindDocument(documentId) : revit.Session.Document) ?? throw new ContractException(new DocumentClosedError());
            var conditions = request.Conditions.Select(ParseCondition).ToArray();
            var elements = document.Elements.Where(element => IsMatch(element, request) && conditions.All(condition => IsMet(condition, element))).ToArray();

            return new FindElementsResult
            {
                Objects = elements.Skip(request.Skip).Take(request.Take).Select(element => reader.Describe(objects.Open(element))).ToArray(),
                Skip = request.Skip,
                TotalCount = elements.Length
            };
        }, cancellationToken);
    }

    private bool IsMatch(SampleElement element, FindElementsRequest request)
    {
        return (request.Text is null || element.Title.Contains(request.Text, StringComparison.OrdinalIgnoreCase))
               && (request.Category is null || element.Category.Name.Equals(request.Category, StringComparison.OrdinalIgnoreCase) || element.Category.BuiltInCategory.Equals(request.Category, StringComparison.OrdinalIgnoreCase))
               && (request.Level is null || string.Equals(element.Level?.Name, request.Level, StringComparison.OrdinalIgnoreCase))
               && (request.Class is null || reader.IsInstance(element, request.Class))
               && (request.Parameter is null || FindParameter(element, request.Parameter) is not null);
    }

    /// <summary>
    ///     Checks the parameter of an element in the units of the project.
    /// </summary>
    private static bool IsMet(ParameterCondition condition, SampleElement element)
    {
        var parameter = FindParameter(element, condition.ParameterName);

        return parameter switch
        {
            null => false,
            { Value: SampleQuantity quantity } => condition.IsMet(element.Document.Units.Convert(quantity).Value, element.Document.Units.GetUnit(quantity.Kind).Accuracy),
            _ => condition.IsMet(parameter.ValueText ?? string.Empty)
        };
    }

    private static SampleParameter? FindParameter(SampleElement element, string name)
    {
        return SampleParameter.Find(element.Parameters, name) ?? element.Parameters.FirstOrDefault(parameter => parameter.Name.Equals(name, StringComparison.OrdinalIgnoreCase) || parameter.BuiltInParameter?.Equals(name, StringComparison.OrdinalIgnoreCase) is true);
    }

    private static ParameterCondition ParseCondition(string text)
    {
        return ParameterCondition.TryParse(text, out var condition) ? condition : throw new ContractException(new NotFoundError { MissingPart = text });
    }
}
