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
using System.Text.Encodings.Web;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Cli.Output;

/// <summary>
///     Formats the values of members as JSON with one object on each line.
/// </summary>
internal static class JsonText
{
    private const string Null = "null";

    /// <summary>
    ///     Formats the objects of a response.
    /// </summary>
    /// <param name="objects">The JSON of each object.</param>
    /// <returns>The array of the objects.</returns>
    public static string FormatDocument(IReadOnlyCollection<string> objects)
    {
        return objects.Count == 0 ? "[]" : $"[{Environment.NewLine}    {string.Join($",{Environment.NewLine}    ", objects)}{Environment.NewLine}]";
    }

    /// <summary>
    ///     Formats an object.
    /// </summary>
    /// <param name="fields">The names of the fields and the JSON of their values.</param>
    /// <returns>The object in one line.</returns>
    public static string FormatObject(params IEnumerable<(string Name, string Value)> fields)
    {
        return $"{{ {string.Join(", ", fields.Select(static field => $"{FormatText(field.Name)}: {field.Value}"))} }}";
    }

    /// <summary>
    ///     Formats a list of texts.
    /// </summary>
    /// <param name="texts">The texts.</param>
    /// <returns>The array in one line.</returns>
    public static string FormatList(IEnumerable<string> texts)
    {
        return $"[{string.Join(", ", texts.Select(FormatText))}]";
    }

    /// <summary>
    ///     Formats a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in quotes.</returns>
    public static string FormatText(string text)
    {
        return $"\"{JavaScriptEncoder.UnsafeRelaxedJsonEscaping.Encode(text)}\"";
    }

    /// <summary>
    ///     Formats the value of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The value, the exception of a failed member, or <c>null</c> if the add-in didn't call the member.</returns>
    public static string FormatMember(InspectedMember member)
    {
        return member switch
        {
            { Exception: { } exception } => FormatObject(("exception", FormatObject(("type", FormatText(exception.Type)), ("message", FormatText(exception.Message))))),
            { Value: { } value } => FormatValue(value),
            _ => Null
        };
    }

    private static string FormatValue(InspectedValue value)
    {
        return value switch
        {
            NullValue or VoidValue => Null,
            BooleanValue boolean => boolean.Value ? "true" : "false",
            NumberValue number => FormatNumber(number.Value),
            QuantityValue quantity => FormatObject(("internalValue", FormatNumber(quantity.InternalValue)), ("text", FormatText(quantity.Text))),
            VectorValue vector => FormatObject(("x", FormatNumber(vector.X)), ("y", FormatNumber(vector.Y)), ("z", FormatNumber(vector.Z))),
            CollectionValue collection => FormatObject(("itemCount", FormatNumber(collection.ItemCount)), ("firstItems", FormatList(collection.FirstItems))),
            TextValue or ColorValue or EnumValue or FileValue or ForgeTypeIdValue or InvalidElementIdValue or ImageValue or ObjectValue or UnknownValue => FormatText(value.Text)
        };
    }

    private static string FormatNumber(double number)
    {
        var text = number.ToString(CultureInfo.InvariantCulture);

        // The contracts also use the names of these numbers as a text
        return double.IsFinite(number) ? text : FormatText(text);
    }
}
