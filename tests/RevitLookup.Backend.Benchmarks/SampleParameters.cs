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

namespace RevitLookup.Backend.Benchmarks;

/// <summary>
///     Represents the length of an element.
/// </summary>
/// <param name="Element">The element.</param>
/// <param name="Feet">The number in feet.</param>
internal sealed record SampleParameter(SampleElement Element, double Feet);

/// <summary>
///     Represents the lengths of the elements.
/// </summary>
internal sealed class SampleParameters : IRevitParameters
{
    /// <summary>
    ///     The name of the parameter with the length.
    /// </summary>
    public const string LengthName = "Length";

    /// <inheritdoc />
    public string YesNoLabel => "Yes/No";

    /// <inheritdoc />
    public IReadOnlyList<object> GetVisibleParameters(object element)
    {
        return [];
    }

    /// <inheritdoc />
    public IReadOnlyList<object> GetParameters(object element)
    {
        return [];
    }

    /// <inheritdoc />
    public IReadOnlyList<object> GetCollectionParameters(object value)
    {
        return [];
    }

    /// <inheritdoc />
    public object GetElement(object parameter)
    {
        return ((SampleParameter)parameter).Element;
    }

    /// <inheritdoc />
    public object? ParseBuiltInParameter(string name)
    {
        return null;
    }

    /// <inheritdoc />
    public object? FindBuiltInParameter(object element, object builtInParameter)
    {
        return null;
    }

    /// <inheritdoc />
    public object? FindSharedParameter(object element, Guid guid)
    {
        return null;
    }

    /// <inheritdoc />
    public object? FindParameter(object element, string name)
    {
        return element is SampleElement { Length: { } feet } sampleElement && name == LengthName ? new SampleParameter(sampleElement, feet) : null;
    }

    /// <inheritdoc />
    public IReadOnlyList<object> FindParameters(object element, string name)
    {
        return FindParameter(element, name) is { } parameter ? [parameter] : [];
    }

    /// <inheritdoc />
    public long GetId(object parameter)
    {
        return 0;
    }

    /// <inheritdoc />
    public string GetName(object parameter)
    {
        return LengthName;
    }

    /// <inheritdoc />
    public ParameterDefinition GetDefinition(object parameter)
    {
        return new ParameterDefinition(string.Empty, BuiltInParameter: null, Guid: null, ParameterStorage.Number, typeof(double), IsReadOnly: true);
    }

    /// <inheritdoc />
    public ParameterContent ReadContent(object parameter)
    {
        return new ParameterContent(ParameterStorage.Number, ((SampleParameter)parameter).Feet, QuantityKind.Length);
    }

    /// <inheritdoc />
    public string? GetText(object parameter)
    {
        return null;
    }

    /// <inheritdoc />
    public bool TryParseNumber(object parameter, object specification, string text, out double number, out string? reason)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public bool TryWrite(object parameter, object value)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public bool TryWriteText(object parameter, string text)
    {
        throw new NotSupportedException();
    }
}
