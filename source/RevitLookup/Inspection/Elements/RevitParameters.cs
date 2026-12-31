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

using System.Collections;
using System.Globalization;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Inspection.Objects;
using RevitLookup.Inspection.Values;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Inspection.Elements;

/// <summary>
///     Represents the parameters of the elements in this Revit.
/// </summary>
/// <param name="units">The units of the quantities.</param>
internal sealed class RevitParameters(RevitUnits units) : IRevitParameters
{
    private static YesNoWords Words => field ??= YesNoWords.Parse(GetYesNoLabel());

    /// <inheritdoc />
    /// <remarks>The list is also empty if Revit rejects the request.</remarks>
    public IReadOnlyList<object> GetParameters(object value)
    {
        return value switch
        {
            Element element => element.FindId() is null ? [] : GetAll(element),
            _ => GetAllInCollection(value)
        };
    }

    /// <inheritdoc />
    /// <remarks>
    ///     A path contains the identifier of a built-in parameter and the name of another one.
    ///     If several parameters have the same name, the path of a shared parameter contains its GUID, therefore the name selects the parameter that has neither an identifier nor a GUID.
    ///     Without such a parameter, the name selects a shared one.
    /// </remarks>
    public object? FindParameter(object value, string key)
    {
        return value is Element element ? Find(element, key) : FindInCollection(value, key);
    }

    /// <inheritdoc />
    public InspectedMember DescribeParameter(object parameter, object owner)
    {
        var elementParameter = (Parameter)parameter;
        var element = owner as Element ?? elementParameter.Element;
        var definition = elementParameter.Definition;

        return new InspectedMember
        {
            Kind = MemberKind.Parameter,
            Name = definition.Name,
            Group = GetGroupName(definition),
            BuiltInParameter = GetIdentifier(definition),
            Guid = GetGuid(elementParameter, element),
            DeclaringType = element.GetType().ToString(),
            ReturnType = GetValueType(elementParameter.StorageType).ToString(),
            CanWrite = !elementParameter.IsReadOnly,
            Options = IsYesNo(definition) ? [Words.Yes, Words.No] : null,
            State = MemberState.Pending
        };
    }

    /// <inheritdoc />
    public object ReadParameter(object parameter, UnitSystem unitSystem)
    {
        var elementParameter = (Parameter)parameter;

        return Read(elementParameter, units.CreateConverter(unitSystem, elementParameter.Element.Document));
    }

    /// <inheritdoc />
    /// <remarks>The text is a number in the units of the project, <c>Yes</c> or <c>No</c> in English or in the language of Revit, the ID of an element, or the text itself.</remarks>
    public bool TryWriteParameter(object parameter, string text, out string? reason)
    {
        return TryWrite((Parameter)parameter, text, out reason);
    }

    /// <summary>
    ///     Creates a function that finds a parameter in many elements.
    /// </summary>
    /// <param name="key">The name of the <see cref="BuiltInParameter" />, the GUID, or the name of the parameter.</param>
    /// <returns>The function, which returns <see langword="null" /> if the element has no such parameter.</returns>
    /// <remarks>Only the Revit thread calls the method and the function.</remarks>
    public static Func<Element, Parameter?> CreateSearch(string key)
    {
        var isBuiltInParameter = Enum.IsDefined(typeof(BuiltInParameter), key);
        var builtInParameter = Enum.TryParse<BuiltInParameter>(key, ignoreCase: true, out var parsedParameter) ? parsedParameter : BuiltInParameter.INVALID;
        var hasGuid = Guid.TryParse(key, out var guid);

        return FindParameter;

        Parameter? FindParameter(Element element)
        {
            if (hasGuid)
            {
                return element.get_Parameter(guid);
            }

            // The exact name of an identifier requires no search in the names of the element
            if (isBuiltInParameter)
            {
                return element.get_Parameter(builtInParameter);
            }

            if (element.LookupParameter(key) is { } namedParameter)
            {
                return namedParameter;
            }

            if (builtInParameter is not BuiltInParameter.INVALID)
            {
                return element.get_Parameter(builtInParameter);
            }

            return element.Parameters
                .Cast<Parameter>()
                .FirstOrDefault(parameter => parameter.Definition.Name.Equals(key, StringComparison.OrdinalIgnoreCase));
        }
    }

    private static IReadOnlyList<Parameter> GetAll(Element element)
    {
        try
        {
            var visibleParameters = element.GetOrderedParameters();
            var visibleIds = new HashSet<ElementId>(visibleParameters.Select(static parameter => parameter.Id));

            return [..visibleParameters, ..element.Parameters.Cast<Parameter>().Where(parameter => !visibleIds.Contains(parameter.Id))];
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException)
        {
            // The property with the parameters shows the exception among the members of the element
            return [];
        }
    }

    private static IReadOnlyList<Parameter> GetAllInCollection(object collection)
    {
        try
        {
            var parameters = GetItems(collection).ToArray();
            if (parameters is not [{ Element: { } element }, ..] || parameters.Any(parameter => !IsSame(parameter.Element, element)))
            {
                return [];
            }

            var parameterIds = new HashSet<ElementId>(parameters.Select(static parameter => parameter.Id));

            var orderedParameters = GetAll(element).Where(parameter => parameterIds.Contains(parameter.Id)).ToArray();

            return orderedParameters.Length == parameterIds.Count ? orderedParameters : [];
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException)
        {
            // The request of the items returns the exception
            return [];
        }
    }

    private static Parameter? FindInCollection(object collection, string key)
    {
        return GetItems(collection).FirstOrDefault()?.Element is { } element && Find(element, key) is { } parameter && GetItems(collection).Any(item => item.Id == parameter.Id && IsSame(item.Element, element)) ? parameter : null;
    }

    private static Parameter? Find(Element element, string key)
    {
        var parameter = CreateSearch(key).Invoke(element);
        if (parameter?.Definition.Name != key)
        {
            return parameter;
        }

        return element.GetParameters(key)
            .Where(static namedParameter => GetIdentifier(namedParameter.Definition) is null)
            .OrderBy(static namedParameter => namedParameter.IsShared)
            .FirstOrDefault() ?? parameter;
    }

    private static object Read(Parameter parameter, QuantityConverter converter)
    {
        if (!parameter.HasValue)
        {
            return CreateNull(parameter.StorageType is StorageType.String ? NullShape.Text : NullShape.Object);
        }

        return parameter.StorageType switch
        {
            StorageType.String => parameter.AsString() ?? (object)CreateNull(NullShape.Text),
            StorageType.Double => converter.Convert(parameter.AsDouble(), parameter.Definition) ?? (object)parameter.AsDouble(),
            StorageType.Integer when IsYesNo(parameter.Definition) => CreateYesNo(parameter),
            // The text of a list isn't a number
            StorageType.Integer when parameter.AsValueString() is { Length: > 0 } text && !double.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) => new EnumValue { Name = text, Text = text },
            StorageType.Integer => parameter.AsInteger(),
            StorageType.ElementId => parameter.AsElementId(),
            _ => CreateNull(NullShape.Object)
        };
    }

    private static bool TryWrite(Parameter parameter, string text, out string? reason)
    {
        reason = null;

        return parameter.StorageType switch
        {
            StorageType.String => parameter.Set(text),
            StorageType.Double => TryWriteNumber(parameter, text, out reason),
            StorageType.Integer when IsYesNo(parameter.Definition) && (Words.FindNumber(text) ?? YesNoWords.English.FindNumber(text)) is { } number => parameter.Set(number),
            StorageType.Integer when int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var storedNumber) => parameter.Set(storedNumber),
            StorageType.Integer => parameter.SetValueString(text),
            StorageType.ElementId => long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) && value.ToElementId() is { } elementId && parameter.Set(elementId),
            _ => false
        };
    }

    private static bool TryWriteNumber(Parameter parameter, string text, out string? reason)
    {
        reason = null;

        if (RevitValues.GetMeasurableSpec(parameter.Definition) is not { } specTypeId)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && parameter.Set(number);
        }

        var units = parameter.Element.Document.GetUnits();

        // The values of the contract have a decimal point also in a project with a decimal comma
        if (units.DecimalSymbol is DecimalSymbol.Comma && !text.Contains(','))
        {
            units.DigitGroupingSymbol = DigitGroupingSymbol.Comma;
            units.DecimalSymbol = DecimalSymbol.Dot;
        }

        if (UnitFormatUtils.TryParse(units, specTypeId, text, out var value, out var message))
        {
            return parameter.Set(value);
        }

        reason = string.IsNullOrEmpty(message) ? null : message;

        return false;
    }

    private static EnumValue CreateYesNo(Parameter parameter)
    {
        var name = parameter.AsInteger() == 0 ? Words.No : Words.Yes;

        return new EnumValue { Name = name, Text = parameter.AsValueString() is { Length: > 0 } text ? text : name };
    }

    private static bool IsYesNo(Definition definition)
    {
#if REVIT2022_OR_GREATER
        return definition.GetDataType() == SpecTypeId.Boolean.YesNo;
#else
        return definition.ParameterType is ParameterType.YesNo;
#endif
    }

    private static string GetYesNoLabel()
    {
#if REVIT2022_OR_GREATER
        return LabelUtils.GetLabelForSpec(SpecTypeId.Boolean.YesNo);
#else
        return LabelUtils.GetLabelFor(ParameterType.YesNo);
#endif
    }

    private static IEnumerable<Parameter> GetItems(object collection)
    {
        return collection is ParameterSet or ParameterMap or ICollection<Parameter> ? ((IEnumerable)collection).OfType<Parameter>() : [];
    }

    private static bool IsSame(Element? element, Element other)
    {
        return element is not null && element.Id == other.Id && element.Document.Equals(other.Document);
    }

    private static NullValue CreateNull(NullShape shape)
    {
        return new NullValue { Shape = shape, Text = ValueText.Null };
    }

    private static string? GetIdentifier(Definition definition)
    {
        return definition is InternalDefinition { BuiltInParameter: not BuiltInParameter.INVALID and var builtInParameter } ? builtInParameter.ToString() : null;
    }

    private static Guid? GetGuid(Parameter parameter, Element element)
    {
        return parameter.IsShared && GetIdentifier(parameter.Definition) is null && element.GetParameters(parameter.Definition.Name).Count > 1 ? parameter.GUID : null;
    }

    private static string GetGroupName(Definition definition)
    {
#if REVIT2022_OR_GREATER
        return LabelUtils.GetLabelForGroup(definition.GetGroupTypeId());
#else
        return LabelUtils.GetLabelFor(definition.ParameterGroup);
#endif
    }

    private static Type GetValueType(StorageType storageType)
    {
        return storageType switch
        {
            StorageType.String => typeof(string),
            StorageType.Double => typeof(double),
            StorageType.Integer => typeof(int),
            StorageType.ElementId => typeof(ElementId),
            _ => typeof(object)
        };
    }
}
