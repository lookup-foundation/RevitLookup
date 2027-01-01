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
using Avalonia.Media;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;
using ColorValue = RevitLookup.Contracts.Inspection.Values.ColorValue;
using QuantityValue = RevitLookup.Contracts.Inspection.Values.QuantityValue;
using TextValue = RevitLookup.Contracts.Inspection.Values.TextValue;
using VectorValue = RevitLookup.Contracts.Inspection.Values.VectorValue;

namespace RevitLookup.Desktop.Inspector.Details.NamedValues;

/// <summary>
///     Creates the named values that describe a member or an item.
/// </summary>
/// <param name="numberFormat">The format of the numbers.</param>
internal sealed class MemberValues(NumberFormat numberFormat)
{
    private const string Length = "Length";
    private static readonly string[] ConversionNames = [Length, "Area", "Volume", "Angle"];

    /// <summary>
    ///     Creates the named values that describe a member.
    /// </summary>
    /// <param name="subject">The member.</param>
    /// <param name="additionalDetails">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
    /// <returns>The named values.</returns>
    public IEnumerable<NamedValue> Create(MemberSubject subject, AdditionalDetails? additionalDetails)
    {
        var member = subject.Member;

        return
        [
            .. CreateResult(member, additionalDetails),
            .. CreatePreviousValue(member, subject.PreviousText),
            .. CreateDeclaration(member)
        ];
    }

    /// <summary>
    ///     Creates the named values that describe a set.
    /// </summary>
    /// <param name="set">The description of the set.</param>
    /// <returns>The members that the charts don't show.</returns>
    public static IEnumerable<NamedValue> Create(SetOverview set)
    {
        return
        [
            .. CreateText("One value", set.CommonMembers),
            .. CreateText("Unique values", string.Join(", ", set.UniqueMembers))
        ];
    }

    /// <summary>
    ///     Creates the named values that describe the values of a member of a set.
    /// </summary>
    /// <param name="subject">The member.</param>
    /// <returns>The common value or the summary of the different ones, and the declaration of the member.</returns>
    public IEnumerable<NamedValue> Create(ComparedMemberSubject subject)
    {
        var values = subject.Row.Values;

        return
        [
            .. values.IsDifferent ? CreateSummary(subject.Distribution) : CreateResult(values.Frequencies[0].Member, AdditionalDetails.Empty),
            .. CreateDeclaration(values.Declaration)
        ];
    }

    /// <summary>
    ///     Creates the possible meanings of a number, or of the coordinates of a point.
    /// </summary>
    /// <param name="value">The value of the member or the item, or <see langword="null" />.</param>
    /// <param name="convertibleNumber">The number whose unit the Revit API doesn't return, or <see langword="null" />.</param>
    /// <param name="additionalDetails">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
    /// <returns>The number as a length, an area, a volume, and an angle, the coordinates as lengths, or an empty list for another value.</returns>
    /// <remarks>
    ///     The Revit API returns a length and an angle as the same <see cref="double" />, and only a person knows which of them it is.
    ///     While Revit converts the number, the named values have no text. The value of a point contains its lengths.
    /// </remarks>
    public IEnumerable<NamedValue> CreateConversions(InspectedValue? value, double? convertibleNumber, AdditionalDetails? additionalDetails)
    {
        return (value, convertibleNumber, additionalDetails) switch
        {
            (VectorValue { Quantities: { } coordinates }, _, _) => [NamedValue.CreateQuantities(Length, coordinates, NumberFormat.Separator, numberFormat)],
            (_, null, _) => [],
            (_, _, null) => ConversionNames.Select(static name => new NamedValue { Name = name, Text = null }),
            (_, _, { Conversions: { } conversions }) => ConversionNames.Zip([conversions.Length, conversions.Area, conversions.Volume, conversions.Angle], (name, quantity) => NamedValue.CreateQuantity(name, quantity, numberFormat)),
            _ => []
        };
    }

    /// <summary>
    ///     Creates the named values that describe an exception.
    /// </summary>
    /// <param name="exception">The exception of a member or a variant.</param>
    /// <returns>The class and the message.</returns>
    public static IEnumerable<NamedValue> CreateException(MemberExceptionInfo exception)
    {
        return [.. CreateText("Exception", CSharpTypeName.Format(exception.Type)), .. CreateText("Message", exception.Message)];
    }

    /// <summary>
    ///     Creates the named values that describe a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="additionalDetails">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
    /// <returns>The named values.</returns>
    public IEnumerable<NamedValue> CreateValue(InspectedValue value, AdditionalDetails? additionalDetails)
    {
        return value switch
        {
            VoidValue => [],
            NumberValue or VectorValue => [NamedValue.CreateRounded("Value", value.Text, numberFormat.Format(value))],
            QuantityValue quantity => [NamedValue.CreateQuantity("Value", quantity, numberFormat), CreateInternalValue(quantity)],
            ColorValue color when Color.TryParse(color.Hex, out var parsedColor) => CreateColor(color.Hex, parsedColor),
            FileValue file => CreatePath(new PathValue(file.Path)),
            ForgeTypeIdValue typeId => [.. CreateText("Label", typeId.Label), .. CreateText("TypeId", typeId.Id)],
            ImageValue image => [CreateNumber("Size", $"{image.WidthPixels} × {image.HeightPixels} px"), .. CreateClass(additionalDetails)],
            TextValue { IsLong: true } text => [CreateNumber("Length", $"{text.FullLength:N0} characters")],
            ObjectValue => [NamedValue.CreateRounded("Value", value.Text, numberFormat.Format(value)), .. CreateClass(additionalDetails)],
            CollectionValue collection => [.. CreateText("Value", collection.Text), .. CreateItems(collection)],
            _ => [new NamedValue { Name = "Value", Text = value.Text }]
        };
    }

    /// <summary>
    ///     Creates the time and the memory of the evaluation of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The time and the memory, or an empty list if the member isn't evaluated.</returns>
    /// <remarks>While Revit reads the member, both named values have no text.</remarks>
    public static IEnumerable<NamedValue> CreatePerformance(InspectedMember member)
    {
        if (member.State is MemberState.Pending)
        {
            yield return new NamedValue { Name = "Time", Text = null };
            yield return new NamedValue { Name = "Allocated size", Text = null };
            yield break;
        }

        if (member.ComputationMilliseconds is { } milliseconds)
        {
            yield return new NamedValue { Name = "Time", Text = PerformanceText.FormatTime(milliseconds) };
        }

        if (member.AllocatedBytes is { } bytes)
        {
            yield return new NamedValue { Name = "Allocated size", Text = PerformanceText.FormatSize(bytes) };
        }
    }

    private IEnumerable<NamedValue> CreateSummary(Distribution distribution)
    {
        yield return CreateNumber("Values", $"{distribution.ValueCount:N0}");

        if (distribution.Numbers is not { NumberCount: > 1 } numbers)
        {
            yield break;
        }

        yield return NamedValue.CreateRounded("Minimum", numbers.Format(numbers.Minimum, NumberFormat.AllDigits), numbers.Format(numbers.Minimum, numberFormat));
        yield return NamedValue.CreateRounded("Maximum", numbers.Format(numbers.Maximum, NumberFormat.AllDigits), numbers.Format(numbers.Maximum, numberFormat));
        yield return NamedValue.CreateRounded("Average", numbers.Format(numbers.Average, NumberFormat.AllDigits), numbers.FormatResult(numbers.Average, numberFormat));
        yield return NamedValue.CreateRounded("Sum", numbers.Format(numbers.Sum, NumberFormat.AllDigits), numbers.FormatResult(numbers.Sum, numberFormat));
    }

    private IEnumerable<NamedValue> CreateResult(InspectedMember member, AdditionalDetails? additionalDetails)
    {
        return member switch
        {
            { State: MemberState.Pending } => [new NamedValue { Name = "Value", Text = null }],
            { State: MemberState.Failed, Exception: { } exception } => CreateException(exception),
            { State: MemberState.Evaluated, Value: { } value } => CreateValue(value, additionalDetails),
            _ => []
        };
    }

    private IEnumerable<NamedValue> CreateClass(AdditionalDetails? additionalDetails)
    {
        return additionalDetails switch
        {
            null => [new NamedValue { Name = "Class", Text = null }],
            { Object: { } inspectedObject } => [.. CreateText("Class", CSharpTypeName.Format(inspectedObject.Type)), .. ShapeValues.Create(inspectedObject, additionalDetails, numberFormat)],
            _ => []
        };
    }

    private static IEnumerable<NamedValue> CreateColor(string hex, Color color)
    {
        var hsl = color.ToHsl();

        return
        [
            CreateNumber("HEX", $"{hex}"),
            CreateNumber("RGB", $"{color.R}, {color.G}, {color.B}"),
            CreateNumber("HSL", $"{hsl.H:0}°, {hsl.S * 100:0} %, {hsl.L * 100:0} %")
        ];
    }

    private static IEnumerable<NamedValue> CreatePath(PathValue path)
    {
        return [.. CreateText("Name", path.Name), .. CreateText("Folder", path.Folder)];
    }

    private IEnumerable<NamedValue> CreateItems(CollectionValue collection)
    {
        return collection.FirstItems.Any(static item => item.Length > 0) ? [NamedValue.CreateRounded("Contains", FormatItems(collection, NumberFormat.AllDigits), FormatItems(collection, numberFormat))] : [];
    }

    private static string FormatItems(CollectionValue collection, NumberFormat numberFormat)
    {
        var items = numberFormat.JoinItems(collection);

        return collection.ItemCount > collection.FirstItems.Count ? $"{items}, …" : items;
    }

    private static IEnumerable<NamedValue> CreateDeclaration(InspectedMember member)
    {
        return member.Kind is MemberKind.Parameter
            ? [.. CreateText("Group", member.Group), .. CreateText("Access", member.CanWrite ? "Writable" : "Read-only")]
            : CreateText("Declared in", CSharpTypeName.Format(member.DeclaringType));
    }

    private IEnumerable<NamedValue> CreatePreviousValue(InspectedMember member, string? text)
    {
        return member.Value is { } value && text is not null ? [NamedValue.CreateRounded("Previous value", text, numberFormat.RoundPrevious(value, text))] : CreateText("Previous value", text);
    }

    private NamedValue CreateInternalValue(QuantityValue quantity)
    {
        var text = quantity.InternalValue.ToString(CultureInfo.InvariantCulture);

        return NamedValue.CreateRounded("Internal units", text, numberFormat.Round(text));
    }

    private static IEnumerable<NamedValue> CreateText(string name, string? text)
    {
        return string.IsNullOrEmpty(text) ? [] : [new NamedValue { Name = name, Text = text }];
    }

    private static NamedValue CreateNumber(string name, FormattableString text)
    {
        return new NamedValue { Name = name, Text = text.ToString(CultureInfo.InvariantCulture) };
    }
}
