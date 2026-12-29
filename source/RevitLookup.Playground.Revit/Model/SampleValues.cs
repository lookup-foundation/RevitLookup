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
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Creates the values of the contracts with the texts that the window shows.
/// </summary>
internal static class SampleValues
{
    /// <summary>
    ///     Gets the absent object.
    /// </summary>
    public static NullValue NullObject { get; } = new() { Shape = NullShape.Object, Text = "null" };

    /// <summary>
    ///     Gets the absent text.
    /// </summary>
    public static NullValue NullText { get; } = new() { Shape = NullShape.Text, Text = "null" };

    /// <summary>
    ///     Gets the absent color.
    /// </summary>
    public static NullValue NullColor { get; } = new() { Shape = NullShape.Color, Text = "null" };

    /// <summary>
    ///     Gets the result of a method that returns no value.
    /// </summary>
    public static VoidValue NoReturnValue { get; } = new() { Text = "No return value" };

    /// <summary>
    ///     Gets the ID that names no element.
    /// </summary>
    public static InvalidElementIdValue InvalidElementId { get; } = new() { Text = "-1" };

    /// <summary>
    ///     Gets the collection without items.
    /// </summary>
    public static SampleCollection EmptyCollection { get; } = new(0, static () => []);

    /// <summary>
    ///     Creates the value of a member that returns an object only in some cases.
    /// </summary>
    /// <param name="item">The object, or <see langword="null" /> if the member returns none.</param>
    /// <returns>The value.</returns>
    public static SampleValue Object(SampleObject? item)
    {
        return item is null ? NullObject : item;
    }

    /// <summary>
    ///     Creates the ID of an element.
    /// </summary>
    /// <param name="element">The element, or <see langword="null" /> for the ID that names no element.</param>
    /// <returns>The value.</returns>
    public static SampleValue ElementId(SampleObject? element)
    {
        return element is null ? InvalidElementId : element;
    }

    /// <summary>
    ///     Creates the value of a member that returns a text only in some cases.
    /// </summary>
    /// <param name="text">The text, or <see langword="null" /> if the member returns none.</param>
    /// <returns>The value.</returns>
    public static SampleValue Text(string? text)
    {
        return text is null ? NullText : text;
    }

    /// <summary>
    ///     Creates a value of an enumeration.
    /// </summary>
    /// <param name="name">The name of the value.</param>
    /// <returns>The value.</returns>
    public static EnumValue Enumeration(string name)
    {
        return new EnumValue { Name = name, Text = name };
    }

    /// <summary>
    ///     Creates a color.
    /// </summary>
    /// <param name="hex">The color in the form <c>#RRGGBB</c>.</param>
    /// <returns>The value.</returns>
    public static ColorValue Color(string hex)
    {
        return new ColorValue { Hex = hex, Text = hex };
    }

    /// <summary>
    ///     Creates a path of a file or a folder.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The value.</returns>
    public static FileValue File(string path)
    {
        return new FileValue { Path = path, Text = path };
    }

    /// <summary>
    ///     Creates an image.
    /// </summary>
    /// <param name="type">The full name of the class.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The value.</returns>
    public static SampleImage Image(string type, int width, int height)
    {
        return new SampleImage(type, width, height);
    }

    /// <summary>
    ///     Creates an identifier of a unit.
    /// </summary>
    /// <param name="id">The identifier.</param>
    /// <param name="label">The name of the unit in the user interface of Revit.</param>
    /// <returns>The value.</returns>
    public static ForgeTypeIdValue ForgeTypeId(string id, string label)
    {
        return new ForgeTypeIdValue { Id = id, Label = label, Text = label };
    }

    /// <summary>
    ///     Creates a number.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>The value.</returns>
    public static NumberValue Number(double value)
    {
        return new NumberValue { Value = value, Text = value.ToString(CultureInfo.InvariantCulture) };
    }

    /// <summary>
    ///     Creates a point or a direction.
    /// </summary>
    /// <param name="x">The first coordinate in feet.</param>
    /// <param name="y">The second coordinate in feet.</param>
    /// <param name="z">The third coordinate in feet.</param>
    /// <returns>The value.</returns>
    public static VectorValue Vector(double x, double y, double z)
    {
        return new VectorValue { X = x, Y = y, Z = z, Text = string.Create(CultureInfo.InvariantCulture, $"{x}, {y}, {z}") };
    }

    /// <summary>
    ///     Creates a collection of the specified items.
    /// </summary>
    /// <param name="items">The items.</param>
    /// <returns>The value.</returns>
    public static SampleCollection Collection(IReadOnlyCollection<SampleObject> items)
    {
        return new SampleCollection(items.Count, () => items);
    }

    /// <summary>
    ///     Creates the results of a method for several arguments.
    /// </summary>
    /// <param name="type">The full name of the type of each result.</param>
    /// <param name="variants">The arguments with their results.</param>
    /// <returns>The value.</returns>
    public static SampleCollection Variants(string type, params IReadOnlyList<(string Argument, string Result)> variants)
    {
        return new SampleCollection(variants.Count, () => variants.Select(variant => new SampleObject(type, variant.Argument) { Description = variant.Result })) { Unit = "variants" };
    }
}
