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
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Copying;

/// <summary>
///     Formats the members of objects as JSON in the format of the command <c>revitlookup get --json</c>.
/// </summary>
internal static class MemberJson
{
    private const string Null = "null";
    private const string PathField = "$path";

    /// <summary>
    ///     Formats an object with its members.
    /// </summary>
    /// <param name="path">The path that opens the object, or <see langword="null" /> if it has none.</param>
    /// <param name="members">The members in the order of the fields.</param>
    /// <returns>The object in one line.</returns>
    public static string FormatObject(string? path, IEnumerable<InspectedMember> members)
    {
        return FormatFields([..path is null ? [] : new[] { (PathField, FormatText(path)) }, ..members.Select(member => (member.Path, FormatMember(member)))]);
    }

    /// <summary>
    ///     Formats a list of objects.
    /// </summary>
    /// <param name="objects">The JSON of each object.</param>
    /// <returns>The array with one object in each line.</returns>
    public static string FormatArray(IReadOnlyCollection<string> objects)
    {
        return objects.Count == 0 ? "[]" : $"[{Environment.NewLine}    {string.Join($",{Environment.NewLine}    ", objects)}{Environment.NewLine}]";
    }

    private static string FormatFields(IEnumerable<(string Name, string Value)> fields)
    {
        return $"{{ {string.Join(", ", fields.Select(field => $"{FormatText(field.Name)}: {field.Value}"))} }}";
    }

    private static string FormatMember(InspectedMember member)
    {
        return member switch
        {
            { Exception: { } exception } => FormatFields([("exception", FormatFields([("type", FormatText(exception.Type)), ("message", FormatText(exception.Message))]))]),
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
            QuantityValue quantity => FormatFields([("internalValue", FormatNumber(quantity.InternalValue)), ("text", FormatText(quantity.Text))]),
            VectorValue vector => FormatFields([("x", FormatNumber(vector.X)), ("y", FormatNumber(vector.Y)), ("z", FormatNumber(vector.Z))]),
            CollectionValue collection => FormatFields([("itemCount", FormatNumber(collection.ItemCount)), ("firstItems", $"[{string.Join(", ", collection.FirstItems.Select(FormatText))}]")]),
            TextValue or ColorValue or EnumValue or FileValue or ForgeTypeIdValue or InvalidElementIdValue or ImageValue or ObjectValue or UnknownValue => FormatText(value.Text)
        };
    }

    private static string FormatText(string text)
    {
        return $"\"{JavaScriptEncoder.UnsafeRelaxedJsonEscaping.Encode(text)}\"";
    }

    private static string FormatNumber(double number)
    {
        var text = number.ToString(CultureInfo.InvariantCulture);

        // JSON has no numbers for these values, and the contracts also use their names as a text
        return double.IsFinite(number) ? text : FormatText(text);
    }
}
