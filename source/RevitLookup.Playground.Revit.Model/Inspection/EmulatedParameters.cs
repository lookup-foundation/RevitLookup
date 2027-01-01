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
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Parameters;
using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Reads and writes the parameters of the emulated Revit.
/// </summary>
internal sealed class EmulatedParameters : IRevitParameters
{
    /// <inheritdoc />
    public string YesNoLabel => "Yes/No";

    /// <inheritdoc />
    public IReadOnlyList<object> GetVisibleParameters(object element)
    {
        return FindAll(element, static parameter => parameter.IsVisible);
    }

    /// <inheritdoc />
    public IReadOnlyList<object> GetParameters(object element)
    {
        return FindAll(element, static _ => true);
    }

    /// <inheritdoc />
    public IReadOnlyList<object> GetCollectionParameters(object value)
    {
        return value switch
        {
            ParameterSet parameters => [..parameters.OfType<Parameter>()],
            ICollection<Parameter> parameters => [..parameters],
            _ => []
        };
    }

    /// <inheritdoc />
    public object GetElement(object parameter)
    {
        return ((Parameter)parameter).Element;
    }

    /// <inheritdoc />
    public object? ParseBuiltInParameter(string name)
    {
        return Enum.TryParse<BuiltInParameter>(name, ignoreCase: true, out var identifier) && Enum.IsDefined(identifier) ? identifier : null;
    }

    /// <inheritdoc />
    public object? FindBuiltInParameter(object element, object builtInParameter)
    {
        var identifier = (BuiltInParameter)builtInParameter;

        return FindAll(element, parameter => parameter.Identifier == identifier).FirstOrDefault();
    }

    /// <inheritdoc />
    public object? FindSharedParameter(object element, Guid guid)
    {
        return FindAll(element, parameter => parameter.Guid == guid).FirstOrDefault();
    }

    /// <inheritdoc />
    public object? FindParameter(object element, string name)
    {
        return FindParameters(element, name).FirstOrDefault();
    }

    /// <inheritdoc />
    public IReadOnlyList<object> FindParameters(object element, string name)
    {
        return FindAll(element, parameter => parameter.Name == name);
    }

    /// <inheritdoc />
    public long GetId(object parameter)
    {
        return ((Parameter)parameter).Id.Value;
    }

    /// <inheritdoc />
    public string GetName(object parameter)
    {
        return ((Parameter)parameter).Definition.Name;
    }

    /// <inheritdoc />
    public ParameterDefinition GetDefinition(object parameter)
    {
        var sampleParameter = ((Parameter)parameter).m_proxy;
        var storage = GetStorage(sampleParameter);
        var valueType = storage switch
        {
            ParameterStorage.Text => typeof(string),
            ParameterStorage.Number => typeof(double),
            ParameterStorage.ElementId => typeof(ElementId),
            _ => typeof(int)
        };

        return new ParameterDefinition(sampleParameter.Group, sampleParameter.Identifier?.ToString(), sampleParameter.Guid, storage, valueType, sampleParameter.IsReadOnly);
    }

    /// <inheritdoc />
    public ParameterContent ReadContent(object parameter)
    {
        var sampleParameter = ((Parameter)parameter).m_proxy;

        return sampleParameter.Value switch
        {
            SampleQuantity quantity => new ParameterContent(ParameterStorage.Number, quantity.InternalValue, quantity.Kind),
            _ when sampleParameter.StorageType is StorageType.ElementId => new ParameterContent(ParameterStorage.ElementId, ((Parameter)parameter).AsElementId(), Specification: null),
            var value => new ParameterContent(GetStorage(sampleParameter), value, Specification: null)
        };
    }

    /// <inheritdoc />
    public string? GetText(object parameter)
    {
        return ((Parameter)parameter).m_proxy.ValueText;
    }

    /// <inheritdoc />
    public bool TryParseNumber(object parameter, object specification, string text, out double number, out string? reason)
    {
        var isNumber = ((Parameter)parameter).Element.Document.m_proxy.Units.TryParse(text, (QuantityKind)specification, out number);
        reason = isNumber ? null : "The text is not a number with a unit.";

        return isNumber;
    }

    /// <inheritdoc />
    public bool TryWrite(object parameter, object value)
    {
        var sampleParameter = (Parameter)parameter;

        return value switch
        {
            string text => sampleParameter.Set(text),
            double number => sampleParameter.Set(number),
            int number => sampleParameter.Set(number),
            long elementId => sampleParameter.Set(new ElementId(elementId)),
            _ => false
        };
    }

    /// <inheritdoc />
    public bool TryWriteText(object parameter, string text)
    {
        return ((Parameter)parameter).SetValueString(text);
    }

    private static IReadOnlyList<object> FindAll(object element, Func<SampleParameter, bool> isSuitable)
    {
        return [..((Element)element).m_proxy.Parameters.Where(isSuitable).Select(static parameter => parameter.Object)];
    }

    private static ParameterStorage GetStorage(SampleParameter parameter)
    {
        return parameter.StorageType switch
        {
            StorageType.String => ParameterStorage.Text,
            StorageType.Double => ParameterStorage.Number,
            StorageType.Integer => parameter.Options == ElementParameters.YesNo ? ParameterStorage.YesNo : ParameterStorage.Integer,
            _ => ParameterStorage.ElementId
        };
    }
}
