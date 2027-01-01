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

using System.Globalization;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Finds the parameters of the objects, reads their values, and changes them.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="parameters">The parameters of the elements.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="objects">The objects of Revit.</param>
/// <param name="units">The units of Revit.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class ElementParameters<TDocument>(IRevitParameters parameters, IRevitElements<TDocument> elements, IRevitObjects<TDocument> objects, IRevitUnits<TDocument> units) where TDocument : class
{
    private YesNoLabels Labels => field ??= YesNoLabels.Parse(parameters.YesNoLabel);

    /// <summary>
    ///     Returns the parameters of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The parameters in the order of the Properties palette and then the ones that the palette doesn't show.</returns>
    /// <remarks>An element and a collection of the parameters of one element have parameters. The list of another object is empty.</remarks>
    public IReadOnlyList<object> GetParameters(object value)
    {
        return elements.GetElementId(value) is null ? GetParametersOfCollection(value) : GetParametersOfElement(value);
    }

    /// <summary>
    ///     Finds a parameter of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="key">The name in <c>BuiltInParameter</c>, the GUID, or the name of the parameter.</param>
    /// <returns>The parameter, or <see langword="null" /> if the object has no such parameter.</returns>
    /// <remarks>
    ///     A path contains the identifier of a built-in parameter and the name of another one.
    ///     If several parameters have the same name, the path of a shared parameter contains its GUID, therefore the name selects the parameter that has neither an identifier nor a GUID.
    ///     Without such a parameter, the name selects a shared one.
    /// </remarks>
    public object? FindParameter(object value, string key)
    {
        if (elements.GetElementId(value) is not null)
        {
            return FindParameterOfElement(value, key);
        }

        var items = parameters.GetCollectionParameters(value);

        return items is [var firstItem, ..] && parameters.GetElement(firstItem) is { } element && FindParameterOfElement(element, key) is { } parameter && items.Any(item => IsSameParameter(item, parameter)) ? parameter : null;
    }

    /// <summary>
    ///     Describes the declaration of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="owner">The object that <see cref="GetParameters" /> or <see cref="FindParameter" /> received.</param>
    /// <returns>The pending member without its value.</returns>
    public InspectedMember Describe(object parameter, object owner)
    {
        var name = parameters.GetName(parameter);
        var definition = parameters.GetDefinition(parameter);
        var element = elements.GetElementId(owner) is null ? parameters.GetElement(parameter)! : owner;
        var isSharedNameRepeated = definition is { Guid: not null, BuiltInParameter: null } && parameters.FindParameters(element, name).Count > 1;

        return new InspectedMember
        {
            Kind = MemberKind.Parameter,
            Name = name,
            Group = definition.Group,
            BuiltInParameter = definition.BuiltInParameter,
            Guid = isSharedNameRepeated ? definition.Guid : null,
            DeclaringType = element.GetType().ToString(),
            ReturnType = definition.ValueType.ToString(),
            CanWrite = !definition.IsReadOnly,
            Options = definition.Storage is ParameterStorage.YesNo ? [Labels.Yes, Labels.No] : null,
            State = MemberState.Pending
        };
    }

    /// <summary>
    ///     Reads the value of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="quantityUnitSystem">The unit system of a quantity.</param>
    /// <returns>The value as an <see cref="InspectedValue" />, or the text, the number, or the ID that Revit stores.</returns>
    public object Read(object parameter, QuantityUnitSystem quantityUnitSystem)
    {
        var content = parameters.ReadContent(parameter);

        return content.Value switch
        {
            null => new NullValue { Shape = content.Storage is ParameterStorage.Text ? NullShape.Text : NullShape.Object, Text = ValueText.Null },
            double number => new QuantityConverter<TDocument>(units, objects.GetDocument(parameter), quantityUnitSystem).Convert(number, content.Specification) ?? content.Value,
            int number when content.Storage is ParameterStorage.YesNo => ReadYesNo(parameter, number),
            int when parameters.GetText(parameter) is { Length: > 0 } text && ParseInteger(text) is null => new EnumValue { Name = text, Text = text },
            _ => content.Value
        };
    }

    /// <summary>
    ///     Assigns a new value to a parameter in the open transaction.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="text">The number in the units of the project, <c>Yes</c> or <c>No</c> in English or in the language of Revit, the ID of an element, or the text itself.</param>
    /// <param name="reason">When this method returns, contains the message of Revit if the parameter doesn't accept the text and Revit states the reason.</param>
    /// <returns><see langword="true" /> if the parameter has the new value; otherwise, <see langword="false" />.</returns>
    public bool TryWrite(object parameter, string text, out string? reason)
    {
        reason = null;
        var content = parameters.ReadContent(parameter);

        return content.Storage switch
        {
            ParameterStorage.Text => parameters.TryWrite(parameter, text),
            ParameterStorage.Number when content.Specification is { } specification => parameters.TryParseNumber(parameter, specification, text, out var number, out reason) && parameters.TryWrite(parameter, number),
            ParameterStorage.Number => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && parameters.TryWrite(parameter, number),
            ParameterStorage.YesNo when (Labels.FindNumber(text) ?? YesNoLabels.English.FindNumber(text)) is { } number => parameters.TryWrite(parameter, number),
            ParameterStorage.YesNo or ParameterStorage.Integer when int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) => parameters.TryWrite(parameter, number),
            ParameterStorage.YesNo or ParameterStorage.Integer => parameters.TryWriteText(parameter, text),
            ParameterStorage.ElementId => ArgumentText.ParseId(text) is { } elementId && parameters.TryWrite(parameter, elementId),
            _ => false
        };
    }

    /// <summary>
    ///     Creates a function that finds a parameter in many elements.
    /// </summary>
    /// <param name="key">The name in <c>BuiltInParameter</c>, the GUID, or the name of the parameter.</param>
    /// <returns>The function, which returns <see langword="null" /> if the element has no such parameter.</returns>
    public Func<object, object?> CreateSearch(string key)
    {
        var builtInParameter = parameters.ParseBuiltInParameter(key);
        var isBuiltInParameter = builtInParameter?.ToString() == key;
        Guid? sharedParameter = Guid.TryParse(key, out var guid) ? guid : null;

        return Find;

        object? Find(object element)
        {
            if (sharedParameter is { } parameterGuid)
            {
                return parameters.FindSharedParameter(element, parameterGuid);
            }

            if (isBuiltInParameter)
            {
                return parameters.FindBuiltInParameter(element, builtInParameter!);
            }

            if (parameters.FindParameter(element, key) is { } namedParameter)
            {
                return namedParameter;
            }

            return builtInParameter is null
                ? parameters.GetParameters(element).FirstOrDefault(parameter => parameters.GetName(parameter).Equals(key, StringComparison.OrdinalIgnoreCase))
                : parameters.FindBuiltInParameter(element, builtInParameter);
        }
    }

    /// <summary>
    ///     Creates a function that reads a parameter of many elements of one document.
    /// </summary>
    /// <param name="key">The name in <c>BuiltInParameter</c>, the GUID, or the name of the parameter.</param>
    /// <returns>The function, which returns <see langword="null" /> if the element has no such parameter.</returns>
    public Func<object, ProjectValue?> CreateReader(string key)
    {
        var find = CreateSearch(key);
        var formats = new Dictionary<object, QuantityFormat>();

        return element => find.Invoke(element) is { } parameter ? ReadProjectValue(parameter, formats) : null;
    }

    private ProjectValue ReadProjectValue(object parameter, Dictionary<object, QuantityFormat> formats)
    {
        var content = parameters.ReadContent(parameter);

        switch (content.Value)
        {
            case null:
                return new ProjectValue(string.Empty);
            case string text:
                return new ProjectValue(text);
            case double number when content.Specification is { } specification:
                if (!formats.TryGetValue(specification, out var format))
                {
                    formats[specification] = format = units.GetFormat(specification, objects.GetDocument(parameter), QuantityUnitSystem.Project);
                }

                return new ProjectValue(string.Empty) { Number = format.Convert.Invoke(number), Accuracy = format.Accuracy };
            case double number:
                return new ProjectValue(string.Empty) { Number = number };
            case int number:
                return parameters.GetText(parameter) is { Length: > 0 } integerText
                    ? new ProjectValue(integerText) { Number = ParseInteger(integerText) }
                    : new ProjectValue(ValueText.Format(number)) { Number = number };
            default:
                return new ProjectValue(parameters.GetText(parameter) ?? string.Empty);
        }
    }

    private EnumValue ReadYesNo(object parameter, int number)
    {
        var name = number == 0 ? Labels.No : Labels.Yes;

        return new EnumValue { Name = name, Text = parameters.GetText(parameter) is { Length: > 0 } text ? text : name };
    }

    private IReadOnlyList<object> GetParametersOfElement(object element)
    {
        var visibleParameters = parameters.GetVisibleParameters(element);
        var visibleIds = new HashSet<long>(visibleParameters.Select(parameters.GetId));

        return [..visibleParameters, ..parameters.GetParameters(element).Where(parameter => !visibleIds.Contains(parameters.GetId(parameter)))];
    }

    private IReadOnlyList<object> GetParametersOfCollection(object collection)
    {
        var items = parameters.GetCollectionParameters(collection);

        if (items is not [var firstItem, ..] || parameters.GetElement(firstItem) is not { } element || items.Any(item => !IsSameElement(parameters.GetElement(item), element)))
        {
            return [];
        }

        var itemIds = new HashSet<long>(items.Select(parameters.GetId));
        var orderedParameters = GetParametersOfElement(element).Where(parameter => itemIds.Contains(parameters.GetId(parameter))).ToArray();

        return orderedParameters.Length == itemIds.Count ? orderedParameters : [];
    }

    private object? FindParameterOfElement(object element, string key)
    {
        var parameter = CreateSearch(key).Invoke(element);

        if (parameter is null || parameters.GetName(parameter) != key)
        {
            return parameter;
        }

        return parameters.FindParameters(element, key)
            .Select(namedParameter => (Parameter: namedParameter, Definition: parameters.GetDefinition(namedParameter)))
            .Where(static namedParameter => namedParameter.Definition.BuiltInParameter is null)
            .OrderBy(static namedParameter => namedParameter.Definition.Guid is not null)
            .Select(static namedParameter => namedParameter.Parameter)
            .FirstOrDefault() ?? parameter;
    }

    private bool IsSameParameter(object parameter, object otherParameter)
    {
        return parameters.GetId(parameter) == parameters.GetId(otherParameter) && IsSameElement(parameters.GetElement(parameter), parameters.GetElement(otherParameter));
    }

    private bool IsSameElement(object? element, object? otherElement)
    {
        return element is not null && otherElement is not null && elements.GetElementId(element) == elements.GetElementId(otherElement) && Equals(objects.GetDocument(element), objects.GetDocument(otherElement));
    }

    private static double? ParseInteger(string text)
    {
        return double.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null;
    }
}
