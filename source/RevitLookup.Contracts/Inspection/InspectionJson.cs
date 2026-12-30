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

namespace RevitLookup.Contracts.Inspection;

/// <summary>
///     Formats objects as JSON for a person or a script, with one object in each line.
/// </summary>
/// <remarks>The window copies this text, and the command <c>revitlookup get --json</c> prints it.</remarks>
public static class InspectionJson
{
    private const string Null = "null";
    private const string PathField = "$path";
    private const string ItemCountField = "$itemCount";
    private const string ExceptionField = "$exception";

    /// <summary>
    ///     Formats a list of objects.
    /// </summary>
    /// <param name="objects">The JSON of each object.</param>
    /// <returns>The array with one object in each line.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="objects" /> is <see langword="null" />.</exception>
    public static string FormatArray(IReadOnlyCollection<string> objects)
    {
        ArgumentNullException.ThrowIfNull(objects);

        return objects.Count == 0 ? "[]" : $"[{Environment.NewLine}    {string.Join($",{Environment.NewLine}    ", objects)}{Environment.NewLine}]";
    }

    /// <summary>
    ///     Formats an object with its members.
    /// </summary>
    /// <param name="path">The path that opens the object, or <see langword="null" /> if it has none.</param>
    /// <param name="itemCount">The number of the items, or <see langword="null" /> if the object isn't a collection.</param>
    /// <param name="exception">The exception of the call that returns the object, or <see langword="null" /> if the call succeeded.</param>
    /// <param name="members">The names of the fields and the members with their values. The method ignores them if the object has an exception.</param>
    /// <returns>The object in one line. The fields <c>$path</c> and <c>$itemCount</c> precede the members, and the field <c>$exception</c> replaces them.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="members" /> is <see langword="null" />.</exception>
    public static string FormatObject(string? path, int? itemCount, MemberException? exception, IEnumerable<(string Name, InspectedMember Member)> members)
    {
        ArgumentNullException.ThrowIfNull(members);

        return FormatObject(CreateFields());

        IEnumerable<(string Name, string Value)> CreateFields()
        {
            if (path is not null)
            {
                yield return (PathField, FormatText(path));
            }

            if (itemCount is { } count)
            {
                yield return (ItemCountField, FormatNumber(count));
            }

            if (exception is not null)
            {
                yield return (ExceptionField, FormatException(exception));
                yield break;
            }

            foreach (var (name, member) in members)
            {
                yield return (name, FormatMember(member));
            }
        }
    }

    /// <summary>
    ///     Formats an object.
    /// </summary>
    /// <param name="fields">The names of the fields and the JSON of their values.</param>
    /// <returns>The object in one line.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="fields" /> is <see langword="null" />.</exception>
    public static string FormatObject(params IEnumerable<(string Name, string Value)> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        return $"{{ {string.Join(", ", fields.Select(static field => $"{FormatText(field.Name)}: {field.Value}"))} }}";
    }

    /// <summary>
    ///     Formats a list of texts.
    /// </summary>
    /// <param name="texts">The texts.</param>
    /// <returns>The array in one line.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="texts" /> is <see langword="null" />.</exception>
    public static string FormatTexts(IEnumerable<string> texts)
    {
        ArgumentNullException.ThrowIfNull(texts);

        return $"[{string.Join(", ", texts.Select(FormatText))}]";
    }

    /// <summary>
    ///     Formats a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in quotation marks.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text" /> is <see langword="null" />.</exception>
    public static string FormatText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return $"\"{JavaScriptEncoder.UnsafeRelaxedJsonEscaping.Encode(text)}\"";
    }

    private static string FormatMember(InspectedMember member)
    {
        return member switch
        {
            { Exception: { } exception } => FormatObject(("exception", FormatException(exception))),
            { Value: { } value } => FormatValue(value),
            _ => Null
        };
    }

    private static string FormatException(MemberException exception)
    {
        return FormatObject(("type", FormatText(exception.Type)), ("message", FormatText(exception.Message)));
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
            CollectionValue collection => FormatObject(("itemCount", FormatNumber(collection.ItemCount)), ("firstItems", FormatTexts(collection.FirstItems))),
            TextValue or ColorValue or EnumValue or FileValue or ForgeTypeIdValue or InvalidElementIdValue or ImageValue or ObjectValue or UnknownValue => FormatText(value.Text)
        };
    }

    private static string FormatNumber(double number)
    {
        var text = number.ToString("R", CultureInfo.InvariantCulture);

        // JSON has no numbers for these values, and the contracts also use their names as a text
        return double.IsNaN(number) || double.IsInfinity(number) ? FormatText(text) : text;
    }
}
