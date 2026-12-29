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
using RevitLookup.Contracts.Search;

namespace RevitLookup.Backend.Search;

/// <summary>
///     Represents the conditions of one search.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class SearchFilter<TDocument> where TDocument : class
{
    private readonly Dictionary<long, bool> _categories = [];
    private readonly Dictionary<Type, bool> _classes = [];
    private readonly List<(ParameterCondition Condition, Func<object, ProjectValue?> ReadParameter)> _conditions = [];
    private readonly TDocument _document;
    private readonly IRevitElements<TDocument> _elements;
    private readonly Func<object, bool>? _hasParameter;
    private readonly Dictionary<long, bool> _levels = [];
    private readonly IRevitModel<TDocument> _model;
    private readonly FindElementsRequest _request;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SearchFilter{TDocument}" /> class.
    /// </summary>
    /// <param name="request">The conditions that a client sent.</param>
    /// <param name="document">The document of the elements.</param>
    /// <param name="model">The model that finds the elements.</param>
    /// <param name="elements">The reader of the properties.</param>
    /// <exception cref="ContractException">A text of <see cref="FindElementsRequest.Conditions" /> isn't a comparison.</exception>
    public SearchFilter(FindElementsRequest request, TDocument document, IRevitModel<TDocument> model, IRevitElements<TDocument> elements)
    {
        _request = request;
        _document = document;
        _model = model;
        _elements = elements;
        _hasParameter = request.Parameter is { } parameter ? elements.CreateParameterCheck(parameter) : null;

        foreach (var text in request.Conditions)
        {
            if (!ParameterCondition.TryParse(text, out var condition))
            {
                throw new ContractException(new NotFoundError { MissingPart = text });
            }

            _conditions.Add((condition, elements.CreateParameterReader(condition.ParameterName)));
        }
    }

    /// <summary>
    ///     Checks an element.
    /// </summary>
    /// <param name="elementId">The ID of the element.</param>
    /// <returns><see langword="true" /> if the element meets all conditions; otherwise, <see langword="false" />.</returns>
    public bool IsMatch(long elementId)
    {
        if (_elements.ReadProperties(_document, elementId) is not { } properties || !HasProperties(properties))
        {
            return false;
        }

        return _model.FindElement(_document, elementId) is { } element && HasName(element) && (_hasParameter is null || _hasParameter.Invoke(element)) && _conditions.TrueForAll(item => IsMet(item.Condition, item.ReadParameter(element)));
    }

    private bool HasProperties(ElementProperties properties)
    {
        return HasClass(properties.Class) && HasCategory(properties.CategoryId) && HasLevel(properties.LevelId);
    }

    private bool HasClass(Type elementClass)
    {
        if (_request.Class is not { } className)
        {
            return true;
        }

        if (!_classes.TryGetValue(elementClass, out var isMatch))
        {
            _classes[elementClass] = isMatch = new ObjectType(elementClass, IsStatic: false).GetHierarchy().Any(type => type.IsNamed(className));
        }

        return isMatch;
    }

    private bool HasCategory(long? categoryId)
    {
        return HasName(_request.Category, categoryId, _categories, id => _elements.GetCategoryName(_document, id));
    }

    private bool HasLevel(long? levelId)
    {
        return HasName(_request.Level, levelId, _levels, id => _model.FindElement(_document, id) is { } level ? _model.GetElementName(level) : null);
    }

    private bool HasName(object element)
    {
        return _request.Text is not { } text || _model.GetElementName(element).Contains(text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Checks the name of a group and reads it once for all elements of the group.
    /// </summary>
    private static bool HasName(string? expectedName, long? groupId, Dictionary<long, bool> groups, Func<long, string?> readName)
    {
        if (expectedName is null)
        {
            return true;
        }

        if (groupId is not { } id)
        {
            return false;
        }

        if (!groups.TryGetValue(id, out var isMatch))
        {
            groups[id] = isMatch = string.Equals(readName.Invoke(id), expectedName, StringComparison.OrdinalIgnoreCase);
        }

        return isMatch;
    }

    private static bool IsMet(ParameterCondition condition, ProjectValue? value)
    {
        return value switch
        {
            null => false,
            { Number: { } number } => condition.IsMet(number, value.Accuracy),
            _ => condition.IsMet(value.Text)
        };
    }
}
