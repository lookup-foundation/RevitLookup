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

using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Playground.Revit.Model.Parameters;

/// <summary>
///     Represents a parameter of an element.
/// </summary>
/// <param name="element">The element with the parameter, or <see langword="null" /> for the parameter of a document.</param>
/// <param name="name">The name of the parameter.</param>
/// <param name="identifier">The identifier of the parameter, or <see langword="null" /> for a shared parameter.</param>
/// <param name="storageType">The type that stores the value.</param>
/// <param name="value">The value before the first change: a text, the index in <see cref="Options" />, a quantity, an element, a category, or <see langword="null" />.</param>
internal sealed class SampleParameter(SampleElement? element, string name, BuiltInParameter? identifier, StorageType storageType, object? value)
{
    /// <summary>
    ///     The key of the parameter with the mark of an element.
    /// </summary>
    public const string MarkKey = nameof(BuiltInParameter.ALL_MODEL_MARK);

    /// <summary>
    ///     The numbers of the shared parameters, which no element of the model has.
    /// </summary>
    private const long FirstSharedParameterId = 200_000;

    /// <summary>
    ///     Gets the object of the Revit API.
    /// </summary>
    public Parameter Object => field ??= new Parameter(this);

    /// <summary>
    ///     Gets the element with the parameter, or <see langword="null" /> for the parameter of a document.
    /// </summary>
    public SampleElement? Element => element;

    /// <summary>
    ///     Gets the name of the parameter.
    /// </summary>
    public string Name => name;

    /// <summary>
    ///     Gets the identifier of the parameter, or <see langword="null" /> for a shared parameter.
    /// </summary>
    public BuiltInParameter? Identifier => identifier;

    /// <summary>
    ///     Gets the ID of the parameter.
    /// </summary>
    public ElementId Id => identifier is { } builtInParameter ? new ElementId(builtInParameter) : new ElementId(FirstSharedParameterId + (uint)Guid!.Value.GetHashCode() % 10_000);

    /// <summary>
    ///     Gets the GUID of a shared parameter, or <see langword="null" /> for a built-in parameter.
    /// </summary>
    public Guid? Guid => identifier is null ? System.Guid.Parse(StableHash.CreateGuid($"{Group}: {name}")) : null;

    /// <summary>
    ///     Gets the type that stores the value.
    /// </summary>
    public StorageType StorageType => storageType;

    /// <summary>
    ///     Gets the type of the data.
    /// </summary>
    public ForgeTypeId DataType => (Value: value, StorageType: storageType) switch
    {
        { Value: SampleQuantity { Kind: var kind } } => ProjectUnits.GetSpec(kind),
        { StorageType: StorageType.String } => SpecTypeId.String.Text,
        { StorageType: StorageType.Integer } => Options == ElementParameters.YesNo ? SpecTypeId.Boolean.YesNo : SpecTypeId.Int.Integer,
        _ => new ForgeTypeId(string.Empty)
    };

    /// <summary>
    ///     Gets or initializes the name of the group in the Properties palette.
    /// </summary>
    public string Group { get; init; } = identifier is { } builtInParameter ? ParameterGroup.Find(builtInParameter) : ParameterGroup.Structural;

    /// <summary>
    ///     Gets or initializes the name of the value of the element that the parameter changes.
    /// </summary>
    public string Key { get => field ?? identifier?.ToString() ?? $"{Group}: {name}"; init; }

    /// <summary>
    ///     Gets or initializes the names that the parameter accepts, or <see langword="null" /> if it accepts any text or number.
    /// </summary>
    public string[]? Options { get; init; }

    /// <summary>
    ///     Gets or initializes the text of a parameter that selects no element.
    /// </summary>
    public string EmptyText { get; init; } = "<None>";

    /// <summary>
    ///     Gets a value indicating whether the Properties palette shows the parameter.
    /// </summary>
    public bool IsVisible => Group != ParameterGroup.Other;

    /// <summary>
    ///     Gets a value indicating whether only Revit changes the value.
    /// </summary>
    public bool IsReadOnly { get; init; }

    /// <summary>
    ///     Gets the value.
    /// </summary>
    public object? Value => element is null ? value : element.Read(value, Key);

    /// <summary>
    ///     Gets the text of the value in the units of the project, or <see langword="null" /> if the parameter has no value.
    /// </summary>
    public string? ValueText => Value switch
    {
        int index when Options is not null => Options[index],
        SampleQuantity { Kind: var kind, InternalValue: var number } => element!.Document.Units.GetUnit(kind).Format(number),
        SampleElement item => item.Title,
        SampleCategory category => category.Name,
        null when storageType is StorageType.ElementId => EmptyText,
        var text => text?.ToString()
    };

    /// <summary>
    ///     Replaces the value in the open transaction of the document.
    /// </summary>
    /// <param name="type">The type of the new value.</param>
    /// <param name="newValue">The new value.</param>
    /// <returns><see langword="true" /> if the parameter accepts the value; otherwise, <see langword="false" />.</returns>
    /// <exception cref="Autodesk.Revit.Exceptions.InvalidOperationException">Only Revit changes the value.</exception>
    public bool Write(StorageType type, object? newValue)
    {
        if (IsReadOnly || element is null)
        {
            throw new Autodesk.Revit.Exceptions.InvalidOperationException("The parameter is read-only.");
        }

        var isAccepted = type == storageType && (newValue is not int index || Options is null || index >= 0 && index < Options.Length);
        if (isAccepted)
        {
            element.Set(newValue, Key);
        }

        return isAccepted;
    }
}
