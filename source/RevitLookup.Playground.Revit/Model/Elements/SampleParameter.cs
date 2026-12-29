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
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Units;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements;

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
    ///     Gets the text of the value in the units of the project, or <see langword="null" /> if the parameter has no value.
    /// </summary>
    public string? ValueText => Value switch
    {
        string text => text,
        SampleObject item => item.Name,
        SampleQuantity quantity => element.Document.Units.Convert(quantity).Text,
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
    ///     Replaces the value.
    /// </summary>
    /// <param name="value">The new value.</param>
    /// <returns>The function that restores the previous value.</returns>
    public Action Write(SampleValue value)
    {
        var previousValue = Value;
        Value = value;

        return () => Value = previousValue;
    }

    /// <summary>
    ///     Converts the text of a person to a value of the parameter.
    /// </summary>
    /// <param name="text">The text in the units of the project.</param>
    /// <param name="value">When this method returns, contains the value if the parameter accepts the text.</param>
    /// <returns><see langword="true" /> if the parameter accepts the text; otherwise, <see langword="false" />.</returns>
    public bool TryParse(string text, [NotNullWhen(true)] out SampleValue? value)
    {
        value = Value is SampleQuantity { Kind: var kind } ? element.Document.Units.TryParse(text, kind, out var quantity) ? quantity.Value : null
            : Options is not null ? Options.Contains(text) ? Enumeration(text) : null
            : storageType == "Autodesk.Revit.DB.ElementId" ? FindElement(text) is { } found ? found : null
            : storageType is "System.Int32" or "System.Double" ? double.TryParse(text, storageType == "System.Int32" ? NumberStyles.Integer : NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null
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
            "AsDouble" => Value is SampleQuantity quantity ? quantity : 0,
            "AsInteger" => Options is not null && ValueText is { } option ? Options.IndexOf(option) : 0,
            "AsElementId" => Value is SampleElement value ? value : InvalidElementId,
            "GUID" => builtInParameter is null ? $"{Guid}" : new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "This parameter is not a shared parameter."),
            "GetUnitTypeId" => Value is SampleQuantity { Kind: var kind } && element.Document.Units.GetUnit(kind) is var unit ? ForgeTypeId(unit.TypeId, unit.Label) : new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The parameter does not have a value with units."),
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

    private SampleElement? FindElement(string text)
    {
        return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? element.Document.FindElement(id) : null;
    }
}
