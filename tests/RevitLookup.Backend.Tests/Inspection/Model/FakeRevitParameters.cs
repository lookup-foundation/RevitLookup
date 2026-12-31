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
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Values;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Represents the parameters of the elements of <see cref="FakeRevitModel" />.
/// </summary>
/// <param name="model">The model with the elements.</param>
internal sealed class FakeRevitParameters(FakeRevitModel model) : IRevitParameters
{
    /// <inheritdoc />
    public string YesNoLabel => "Ja/Nein";

    /// <inheritdoc />
    public IReadOnlyList<object> GetVisibleParameters(object element)
    {
        return ((SampleElement)element).Parameters.FindAll(static parameter => !parameter.IsHidden);
    }

    /// <inheritdoc />
    /// <remarks>The order is the opposite of the one in the Properties palette.</remarks>
    public IReadOnlyList<object> GetParameters(object element)
    {
        return [..((SampleElement)element).Parameters.AsEnumerable().Reverse()];
    }

    /// <inheritdoc />
    public IReadOnlyList<object> GetCollectionParameters(object value)
    {
        return value is SampleParameterSet parameters ? [..parameters] : [];
    }

    /// <inheritdoc />
    public object? GetElement(object parameter)
    {
        return model.OpenDocuments.SelectMany(static document => document.Elements.Values).FirstOrDefault(element => element.Parameters.Contains((SampleParameter)parameter));
    }

    /// <inheritdoc />
    /// <remarks>A name in <c>BuiltInParameter</c> consists of capital letters, digits, and underscores.</remarks>
    public object? ParseBuiltInParameter(string name)
    {
        return name.Contains('_') ? name.ToUpperInvariant() : null;
    }

    /// <inheritdoc />
    public object? FindBuiltInParameter(object element, object builtInParameter)
    {
        return ((SampleElement)element).Parameters.Find(parameter => parameter.BuiltInParameter == (string)builtInParameter);
    }

    /// <inheritdoc />
    public object? FindSharedParameter(object element, Guid guid)
    {
        return ((SampleElement)element).Parameters.Find(parameter => parameter.Guid == guid);
    }

    /// <inheritdoc />
    public object? FindParameter(object element, string name)
    {
        return ((SampleElement)element).Parameters.Find(parameter => parameter.Name == name);
    }

    /// <inheritdoc />
    public IReadOnlyList<object> FindParameters(object element, string name)
    {
        return ((SampleElement)element).Parameters.FindAll(parameter => parameter.Name == name);
    }

    /// <inheritdoc />
    public long GetId(object parameter)
    {
        return ((SampleParameter)parameter).Id;
    }

    /// <inheritdoc />
    public string GetName(object parameter)
    {
        return ((SampleParameter)parameter).Name;
    }

    /// <inheritdoc />
    public ParameterDefinition GetDefinition(object parameter)
    {
        var sampleParameter = (SampleParameter)parameter;

        return new ParameterDefinition(sampleParameter.Group, sampleParameter.BuiltInParameter, sampleParameter.Guid, GetStorage(sampleParameter), typeof(object), sampleParameter.IsReadOnly);
    }

    /// <inheritdoc />
    /// <remarks>Only a <see cref="SampleLength" /> has a specification.</remarks>
    public ParameterContent ReadContent(object parameter)
    {
        var sampleParameter = (SampleParameter)parameter;
        sampleParameter.Reading?.Invoke();

        return sampleParameter.Value is SampleLength length
            ? new ParameterContent(ParameterStorage.Number, length.Feet, QuantityKind.Length)
            : new ParameterContent(GetStorage(sampleParameter), sampleParameter.Value, Specification: null);
    }

    /// <inheritdoc />
    public string? GetText(object parameter)
    {
        return ((SampleParameter)parameter).ValueText;
    }

    /// <inheritdoc />
    /// <remarks>Revit states a reason only for an empty text.</remarks>
    public bool TryParseNumber(object parameter, object specification, string text, out double number, out string? reason)
    {
        reason = text.Length == 0 ? "The value is missing." : null;
        var isNumber = double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var millimeters);
        number = millimeters / FakeRevitUnits.MillimetersInFoot;

        return isNumber;
    }

    /// <inheritdoc />
    /// <remarks>The parameter with the ID of an element receives the element.</remarks>
    public bool TryWrite(object parameter, object value)
    {
        var sampleParameter = (SampleParameter)parameter;

        sampleParameter.Value = value switch
        {
            double number when sampleParameter.Value is SampleLength => new SampleLength(number),
            long id => ((SampleElement)GetElement(parameter)!).Document.Elements[id],
            _ => value
        };

        return true;
    }

    /// <inheritdoc />
    /// <remarks>The parameter accepts only the text of its option.</remarks>
    public bool TryWriteText(object parameter, string text)
    {
        return ((SampleParameter)parameter).ValueText == text;
    }

    private static ParameterStorage GetStorage(SampleParameter parameter)
    {
        return parameter.Value switch
        {
            _ when parameter.IsYesNo => ParameterStorage.YesNo,
            null or string => ParameterStorage.Text,
            double or SampleLength => ParameterStorage.Number,
            int => ParameterStorage.Integer,
            _ => ParameterStorage.ElementId
        };
    }
}
