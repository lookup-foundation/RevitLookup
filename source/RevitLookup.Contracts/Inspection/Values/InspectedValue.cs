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

using System.Text.Json.Serialization;
using RevitLookup.Contracts.Serialization;

namespace RevitLookup.Contracts.Inspection.Values;

/// <summary>
///     Represents a value of a member.
/// </summary>
/// <remarks>The text of a value doesn't depend on the language of Windows: a number has a decimal point, and a date has the format ISO 8601.</remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind", TypeClassifier = typeof(UnknownKindClassifier<InspectedValue, UnknownValue>))]
[JsonDerivedType(typeof(NullValue), "null")]
[JsonDerivedType(typeof(VoidValue), "void")]
[JsonDerivedType(typeof(TextValue), "text")]
[JsonDerivedType(typeof(BooleanValue), "boolean")]
[JsonDerivedType(typeof(NumberValue), "number")]
[JsonDerivedType(typeof(QuantityValue), "quantity")]
[JsonDerivedType(typeof(VectorValue), "vector")]
[JsonDerivedType(typeof(ColorValue), "color")]
[JsonDerivedType(typeof(EnumValue), "enum")]
[JsonDerivedType(typeof(FileValue), "file")]
[JsonDerivedType(typeof(ForgeTypeIdValue), "forgeTypeId")]
[JsonDerivedType(typeof(InvalidElementIdValue), "invalidElementId")]
[JsonDerivedType(typeof(ImageValue), "image")]
[JsonDerivedType(typeof(ObjectValue), "object")]
[JsonDerivedType(typeof(CollectionValue), "collection")]
[JsonDerivedType(typeof(UnknownValue), "unknown")]
public closed record InspectedValue
{
    /// <summary>
    ///     Gets or initializes the text of the value.
    /// </summary>
    public required string Text { get; init; }
}

/// <summary>
///     Represents <see langword="null" />.
/// </summary>
public sealed record NullValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the kind of the missing value.
    /// </summary>
    public required NullShape Shape { get; init; }
}

/// <summary>
///     Represents the result of a method that returns no value.
/// </summary>
public sealed record VoidValue : InspectedValue;

/// <summary>
///     Represents a text.
/// </summary>
public sealed record TextValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the number of characters in the full text, or <see langword="null" /> if <see cref="InspectedValue.Text" /> is the full text.
    /// </summary>
    public int? Length { get; init; }
}

/// <summary>
///     Represents a boolean value.
/// </summary>
public sealed record BooleanValue : InspectedValue
{
    /// <summary>
    ///     Gets a value indicating whether the member returned <see langword="true" />.
    /// </summary>
    public required bool Value { get; init; }
}

/// <summary>
///     Represents a number as the Revit API returns it.
/// </summary>
/// <remarks>The JSON of a value that isn't finite is the text <c>NaN</c>, <c>Infinity</c>, or <c>-Infinity</c>.</remarks>
[JsonNumberHandling(JsonNumberHandling.AllowNamedFloatingPointLiterals)]
public sealed record NumberValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the number.
    /// </summary>
    public required double Value { get; init; }
}

/// <summary>
///     Represents a number with its unit.
/// </summary>
/// <remarks>The JSON of a value that isn't finite is the text <c>NaN</c>, <c>Infinity</c>, or <c>-Infinity</c>.</remarks>
[JsonNumberHandling(JsonNumberHandling.AllowNamedFloatingPointLiterals)]
public sealed record QuantityValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the number in <see cref="Unit" />.
    /// </summary>
    public required double Value { get; init; }

    /// <summary>
    ///     Gets or initializes the symbol of the unit, or its name if it has no symbol.
    /// </summary>
    public required string Unit { get; init; }

    /// <summary>
    ///     Gets or initializes the number in the internal unit of Revit.
    /// </summary>
    public required double InternalValue { get; init; }
}

/// <summary>
///     Represents a point or a direction.
/// </summary>
/// <remarks>The JSON of a coordinate that isn't finite is the text <c>NaN</c>, <c>Infinity</c>, or <c>-Infinity</c>.</remarks>
[JsonNumberHandling(JsonNumberHandling.AllowNamedFloatingPointLiterals)]
public sealed record VectorValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the first coordinate.
    /// </summary>
    public required double X { get; init; }

    /// <summary>
    ///     Gets or initializes the second coordinate.
    /// </summary>
    public required double Y { get; init; }

    /// <summary>
    ///     Gets or initializes the third coordinate.
    /// </summary>
    public required double Z { get; init; }

    /// <summary>
    ///     Gets or initializes the three coordinates as lengths, or <see langword="null" /> for a direction, whose length is 1, and for a coordinate that isn't finite.
    /// </summary>
    public IReadOnlyList<QuantityValue>? Quantities { get; init; }
}

/// <summary>
///     Represents a color.
/// </summary>
public sealed record ColorValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the color in the form <c>#RRGGBB</c>, or <c>#AARRGGBB</c> if it is translucent.
    /// </summary>
    public required string Hex { get; init; }
}

/// <summary>
///     Represents a value of an enumeration.
/// </summary>
public sealed record EnumValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the name of the value in the Revit API.
    /// </summary>
    public required string Name { get; init; }
}

/// <summary>
///     Represents the path of a file or a folder.
/// </summary>
public sealed record FileValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the path.
    /// </summary>
    public required string Path { get; init; }
}

/// <summary>
///     Represents a unit, a symbol, a specification, or a group of parameters.
/// </summary>
public sealed record ForgeTypeIdValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the identifier, for example <c>autodesk.unit.unit:millimeters-1.0.1</c>.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     Gets or initializes the name in the language of Revit.
    /// </summary>
    public required string Label { get; init; }
}

/// <summary>
///     Represents the ID that stands for no element.
/// </summary>
public sealed record InvalidElementIdValue : InspectedValue;

/// <summary>
///     Represents an image.
/// </summary>
/// <remarks>The method <see cref="IInspection.GetPreviewAsync" /> returns its pixels.</remarks>
public sealed record ImageValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the identifier of the image.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the number of pixels in a row.
    /// </summary>
    public required int WidthPixels { get; init; }

    /// <summary>
    ///     Gets or initializes the number of rows.
    /// </summary>
    public required int HeightPixels { get; init; }
}

/// <summary>
///     Represents an object that the window opens.
/// </summary>
public sealed record ObjectValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the identifier of the object.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the text that is equal in all values with this object, or <see langword="null" /> if RevitLookup can't compare the object with another one.
    /// </summary>
    /// <remarks>Each value with the same element has a different <see cref="ObjectId" />.</remarks>
    public string? Identity { get; init; }

    /// <summary>
    ///     Gets or initializes the quantity that describes the object, for example the area of a face, or <see langword="null" /> if the object has none.
    /// </summary>
    /// <remarks>The text of the quantity is the end of <see cref="InspectedValue.Text" />.</remarks>
    public QuantityValue? Quantity { get; init; }
}

/// <summary>
///     Represents a collection.
/// </summary>
public sealed record CollectionValue : InspectedValue
{
    /// <summary>
    ///     Gets or initializes the identifier of the collection.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the number of elements.
    /// </summary>
    public required int ItemCount { get; init; }

    /// <summary>
    ///     Gets or initializes the texts of the first elements.
    /// </summary>
    public required IReadOnlyList<string> FirstItems { get; init; }

    /// <summary>
    ///     Gets or initializes the quantities at the ends of <see cref="FirstItems" />, or <see langword="null" /> if no quantity describes the first elements.
    /// </summary>
    /// <remarks>The list has the length of <see cref="FirstItems" />. An element without a quantity has the value <see langword="null" />.</remarks>
    public IReadOnlyList<QuantityValue?>? FirstQuantities { get; init; }
}

/// <summary>
///     Represents a value of a kind that this version of RevitLookup doesn't know.
/// </summary>
public sealed record UnknownValue : InspectedValue;
