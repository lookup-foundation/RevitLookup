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
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Inspection.Objects;
using RevitLookup.Inspection.Values;

namespace RevitLookup.Inspection.Elements;

/// <summary>
///     Represents the parameters of the elements in this Revit.
/// </summary>
internal sealed class RevitParameters : IRevitParameters
{
    /// <inheritdoc />
    public string YesNoLabel
    {
        get
        {
#if REVIT2022_OR_GREATER
            return LabelUtils.GetLabelForSpec(SpecTypeId.Boolean.YesNo);
#else
            return LabelUtils.GetLabelFor(ParameterType.YesNo);
#endif
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<object> GetVisibleParameters(object element)
    {
        return ReadAll(() => ((Element)element).GetOrderedParameters());
    }

    /// <inheritdoc />
    public IReadOnlyList<object> GetParameters(object element)
    {
        return ReadAll(() => ((Element)element).Parameters.Cast<Parameter>());
    }

    /// <inheritdoc />
    public IReadOnlyList<object> GetCollectionParameters(object value)
    {
        return ReadAll(() => value is ParameterSet or ParameterMap or ICollection<Parameter> ? ((IEnumerable)value).OfType<Parameter>() : []);
    }

    /// <inheritdoc />
    public object? GetElement(object parameter)
    {
        return ((Parameter)parameter).Element;
    }

    /// <inheritdoc />
    public object? ParseBuiltInParameter(string name)
    {
        return Enum.TryParse<BuiltInParameter>(name, ignoreCase: true, out var builtInParameter) && Enum.IsDefined(typeof(BuiltInParameter), builtInParameter) && builtInParameter is not BuiltInParameter.INVALID ? builtInParameter : null;
    }

    /// <inheritdoc />
    public object? FindBuiltInParameter(object element, object builtInParameter)
    {
        return ((Element)element).get_Parameter((BuiltInParameter)builtInParameter);
    }

    /// <inheritdoc />
    public object? FindSharedParameter(object element, Guid guid)
    {
        return ((Element)element).get_Parameter(guid);
    }

    /// <inheritdoc />
    public object? FindParameter(object element, string name)
    {
        return ((Element)element).LookupParameter(name);
    }

    /// <inheritdoc />
    public IReadOnlyList<object> FindParameters(object element, string name)
    {
        return [..((Element)element).GetParameters(name)];
    }

    /// <inheritdoc />
    public long GetId(object parameter)
    {
        return ((Parameter)parameter).Id.ToLong();
    }

    /// <inheritdoc />
    public string GetName(object parameter)
    {
        return ((Parameter)parameter).Definition.Name;
    }

    /// <inheritdoc />
    public ParameterDefinition GetDefinition(object parameter)
    {
        var elementParameter = (Parameter)parameter;
        var definition = elementParameter.Definition;

        return new ParameterDefinition(
            GetGroupName(definition),
            definition is InternalDefinition { BuiltInParameter: not BuiltInParameter.INVALID and var builtInParameter } ? builtInParameter.ToString() : null,
            elementParameter.IsShared ? elementParameter.GUID : null,
            GetStorage(elementParameter),
            GetValueType(elementParameter.StorageType),
            elementParameter.IsReadOnly);
    }

    /// <inheritdoc />
    public ParameterContent ReadContent(object parameter)
    {
        var elementParameter = (Parameter)parameter;
        var storage = GetStorage(elementParameter);
        var specification = storage is ParameterStorage.Number ? RevitValues.GetMeasurableSpec(elementParameter.Definition) : null;

        return new ParameterContent(storage, elementParameter.HasValue ? ReadValue(elementParameter) : null, specification);
    }

    /// <inheritdoc />
    public string? GetText(object parameter)
    {
        return ((Parameter)parameter).AsValueString();
    }

    /// <inheritdoc />
    public bool TryParseNumber(object parameter, object specification, string text, out double number, out string? reason)
    {
        var units = ((Parameter)parameter).Element.Document.GetUnits();

        if (units.DecimalSymbol is DecimalSymbol.Comma && !text.Contains(','))
        {
            units.DigitGroupingSymbol = DigitGroupingSymbol.Comma;
            units.DecimalSymbol = DecimalSymbol.Dot;
        }

        var isNumber = UnitFormatUtils.TryParse(units, (ForgeTypeId)specification, text, out number, out var message);
        reason = isNumber || string.IsNullOrEmpty(message) ? null : message;

        return isNumber;
    }

    /// <inheritdoc />
    public bool TryWrite(object parameter, object value)
    {
        var elementParameter = (Parameter)parameter;

        return value switch
        {
            string text => elementParameter.Set(text),
            double number => elementParameter.Set(number),
            int number => elementParameter.Set(number),
            long id => id.ToElementIdOrDefault() is { } elementId && elementParameter.Set(elementId),
            _ => false
        };
    }

    /// <inheritdoc />
    public bool TryWriteText(object parameter, string text)
    {
        return ((Parameter)parameter).SetValueString(text);
    }

    private static IReadOnlyList<object> ReadAll(Func<IEnumerable<Parameter>> getParameters)
    {
        try
        {
            return [..getParameters.Invoke()];
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException)
        {
            // The member with the parameters shows the exception
            return [];
        }
    }

    private static object? ReadValue(Parameter parameter)
    {
        return parameter.StorageType switch
        {
            StorageType.String => parameter.AsString(),
            StorageType.Double => parameter.AsDouble(),
            StorageType.Integer => parameter.AsInteger(),
            StorageType.ElementId => parameter.AsElementId(),
            _ => null
        };
    }

    private static ParameterStorage GetStorage(Parameter parameter)
    {
        return parameter.StorageType switch
        {
            StorageType.String => ParameterStorage.Text,
            StorageType.Double => ParameterStorage.Number,
            StorageType.Integer => IsYesNo(parameter.Definition) ? ParameterStorage.YesNo : ParameterStorage.Integer,
            StorageType.ElementId => ParameterStorage.ElementId,
            _ => ParameterStorage.None
        };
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

    private static bool IsYesNo(Definition definition)
    {
#if REVIT2022_OR_GREATER
        return definition.GetDataType() == SpecTypeId.Boolean.YesNo;
#else
        return definition.ParameterType is ParameterType.YesNo;
#endif
    }

    private static string GetGroupName(Definition definition)
    {
#if REVIT2022_OR_GREATER
        return LabelUtils.GetLabelForGroup(definition.GetGroupTypeId());
#else
        return LabelUtils.GetLabelFor(definition.ParameterGroup);
#endif
    }
}
