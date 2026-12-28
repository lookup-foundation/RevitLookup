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

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Model.Elements.Members;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Represents a parameter of an element.
/// </summary>
/// <param name="element">The element with the parameter.</param>
/// <param name="name">The name of the parameter.</param>
/// <param name="builtInParameter">The name of the parameter in the Revit API, or <see langword="null" /> for a shared parameter.</param>
/// <param name="storageType">The full name of the type that stores the value.</param>
internal sealed class SampleParameter(SampleElement element, string name, string? builtInParameter, string storageType) : SampleObject("Autodesk.Revit.DB.Parameter", name)
{
    /// <summary>
    ///     The smallest difference that the text of a quantity shows.
    /// </summary>
    public const double QuantityAccuracy = 0.01;

    /// <summary>
    ///     The name of the parameter with the mark of an element.
    /// </summary>
    public const string MarkName = "Mark";

    /// <summary>
    ///     Gets the element with the parameter.
    /// </summary>
    public SampleElement Element => element;

    /// <summary>
    ///     Gets the name of the parameter in the Revit API, or <see langword="null" /> for a shared parameter.
    /// </summary>
    public string? BuiltInParameter => builtInParameter;

    /// <summary>
    ///     Gets the GUID of a shared parameter, or <see langword="null" /> for a built-in parameter.
    /// </summary>
    public Guid? Guid => builtInParameter is null ? System.Guid.Parse(StableHash.CreateGuid($"{Group}: {Name}")) : null;

    /// <summary>
    ///     Gets the full name of the type that stores the value.
    /// </summary>
    public string StorageType => storageType;

    /// <summary>
    ///     Gets the name of the group in the Properties palette.
    /// </summary>
    public string Group { get; init; } = builtInParameter is null ? ParameterGroup.Structural : ParameterGroup.Find(builtInParameter);

    /// <summary>
    ///     Gets or initializes the unit, or <see langword="null" /> if the value isn't a quantity.
    /// </summary>
    public ParameterUnit? Unit { get; init; }

    /// <summary>
    ///     Gets or initializes the names that the parameter accepts, or <see langword="null" /> if it accepts any text or number.
    /// </summary>
    public string[]? Options { get; init; }

    /// <summary>
    ///     Gets a value indicating whether only Revit changes the value.
    /// </summary>
    public bool IsReadOnly { get; init; }

    /// <summary>
    ///     Gets or sets the value.
    /// </summary>
    public required SampleValue Value { get; set; }

    /// <inheritdoc />
    public override string? Description => ValueText;

    /// <summary>
    ///     Gets the text of the value, or <see langword="null" /> if the parameter has no value.
    /// </summary>
    public string? ValueText => Value switch
    {
        string text => text,
        SampleObject item => item.Name,
        InspectedValue and NullValue => null,
        InspectedValue value => value.Text,
        _ => null
    };

    /// <summary>
    ///     Finds the parameter that a path selects.
    /// </summary>
    /// <param name="parameters">The parameters of an element.</param>
    /// <param name="key">The name in the Revit API, the GUID, or the name in the language of Revit.</param>
    /// <returns>The parameter, or <see langword="null" /> if no parameter has the key. If several parameters have the same name, the name selects a shared one.</returns>
    public static SampleParameter? Find(IEnumerable<SampleParameter> parameters, string key)
    {
        var hasGuid = System.Guid.TryParse(key, out var guid);

        return parameters
            .Where(parameter => parameter.BuiltInParameter == key || parameter.Name == key || hasGuid && parameter.Guid == guid)
            .OrderBy(parameter => parameter.Name == key && parameter.BuiltInParameter is not null)
            .FirstOrDefault();
    }

    /// <summary>
    ///     Creates a quantity in the units of the project.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <param name="unit">The unit of the number.</param>
    /// <returns>The value.</returns>
    public static QuantityValue CreateQuantity(double value, ParameterUnit unit)
    {
        return new QuantityValue { Value = value, Unit = unit.Symbol, InternalValue = value / unit.InternalUnitSize, Text = string.Create(CultureInfo.InvariantCulture, $"{value:0.##} {unit.Symbol}") };
    }

    /// <summary>
    ///     Converts the text of a person to a value of the parameter.
    /// </summary>
    /// <param name="text">The text in the units of the project.</param>
    /// <param name="value">When this method returns, contains the value if the parameter accepts the text.</param>
    /// <returns><see langword="true" /> if the parameter accepts the text; otherwise, <see langword="false" />.</returns>
    public bool TryParse(string text, [NotNullWhen(true)] out SampleValue? value)
    {
        value = Unit is { } unit ? ParseQuantity(text, unit)
            : Options is not null ? Options.Contains(text) ? Enumeration(text) : null
            : storageType == "Autodesk.Revit.DB.ElementId" ? FindElement(text) is { } found ? found : null
            : text;

        return value is not null;
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "Element" => element,
            "Id" => builtInParameter is { } identifier ? identifier : default(SampleValue?),
            "Definition" => new SampleObject("Autodesk.Revit.DB.InternalDefinition", Name) { Values = GetDefinitionValue },
            "HasValue" => ValueText is not null,
            "UserModifiable" => true,
            "IsReadOnly" => IsReadOnly,
            "IsShared" => builtInParameter is null,
            "StorageType" => Enumeration(storageType switch
            {
                "System.Double" => "Double",
                "System.Int32" => "Integer",
                "System.String" => "String",
                _ => "ElementId"
            }),
            "AsValueString" => ValueText is { } text ? text : NullText,
            "AsString" => storageType == "System.String" && ValueText is { } text ? text : NullText,
            "AsDouble" => Value is InspectedValue and QuantityValue quantity ? quantity.InternalValue : 0,
            "AsInteger" => Options is not null && ValueText is { } option ? Options.IndexOf(option) : 0,
            "AsElementId" => Value is SampleElement value ? value : InvalidElementId,
            "GUID" => builtInParameter is null ? $"{Guid}" : new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "This parameter is not a shared parameter."),
            "GetUnitTypeId" => Unit is { } unit ? ForgeTypeId(unit.ForgeTypeId, unit.Label) : new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The parameter does not have a value with units."),
            _ => DefinitionValues.FindParameterValue(this, memberName)
        };
    }

    private SampleValue? GetDefinitionValue(string memberName)
    {
        return memberName switch
        {
            "Name" => Name,
            "BuiltInParameter" => Enumeration(builtInParameter ?? "INVALID"),
            "Visible" or "VariesAcrossGroups" => true,
            _ => DefinitionValues.Find(this, memberName)
        };
    }

    private static SampleValue? ParseQuantity(string text, ParameterUnit unit)
    {
        var number = text.EndsWith(unit.Symbol, StringComparison.Ordinal) ? text[..^unit.Symbol.Length] : text;

        return double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? CreateQuantity(value, unit) : default(SampleValue?);
    }

    private SampleElement? FindElement(string text)
    {
        return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? element.Document.FindElement(id) : null;
    }
}
