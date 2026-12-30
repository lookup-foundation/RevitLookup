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
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;
using ColorValue = RevitLookup.Contracts.Inspection.Values.ColorValue;
using QuantityValue = RevitLookup.Contracts.Inspection.Values.QuantityValue;
using TextValue = RevitLookup.Contracts.Inspection.Values.TextValue;
using VectorValue = RevitLookup.Contracts.Inspection.Values.VectorValue;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Creates the named values that describe a member or an item.
/// </summary>
internal static class MemberValues
{
    private const string Length = "Length";
    private static readonly string[] ConversionNames = [Length, "Area", "Volume", "Angle"];

    /// <summary>
    ///     Creates the named values that describe a member.
    /// </summary>
    /// <param name="subject">The member.</param>
    /// <param name="supplement">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The named values.</returns>
    public static IEnumerable<NamedValue> Create(MemberSubject subject, DetailsSupplement? supplement, int? decimalDigitCount)
    {
        var member = subject.Member;

        return
        [
            .. CreateResult(member, supplement, decimalDigitCount),
            .. CreatePreviousValue(member, subject.PreviousText, decimalDigitCount),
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
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The common value or the summary of the different ones, and the declaration of the member.</returns>
    public static IEnumerable<NamedValue> Create(ComparedMemberSubject subject, int? decimalDigitCount)
    {
        var values = subject.Row.Values;

        return
        [
            .. values.IsDifferent ? CreateSummary(subject.Distribution, decimalDigitCount) : CreateResult(values.Shares[0].Member, DetailsSupplement.Empty, decimalDigitCount),
            .. CreateDeclaration(values.Declaration)
        ];
    }

    /// <summary>
    ///     Creates the possible meanings of a number, or of the coordinates of a point.
    /// </summary>
    /// <param name="value">The value of the member or the item, or <see langword="null" />.</param>
    /// <param name="convertibleNumber">The number whose unit the Revit API doesn't return, or <see langword="null" />.</param>
    /// <param name="supplement">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The number as a length, an area, a volume, and an angle, the coordinates as lengths, or an empty list for another value.</returns>
    /// <remarks>
    ///     The Revit API returns a length and an angle as the same <see cref="double" />, and only a person knows which of them it is.
    ///     While Revit converts the number, the named values have no text. The value of a point contains its lengths.
    /// </remarks>
    public static IEnumerable<NamedValue> CreateConversions(InspectedValue? value, double? convertibleNumber, DetailsSupplement? supplement, int? decimalDigitCount)
    {
        return (value, convertibleNumber, supplement) switch
        {
            (VectorValue { Quantities: { } coordinates }, _, _) => [CreateQuantities(Length, coordinates, NumberText.Separator, decimalDigitCount)],
            (_, null, _) => [],
            (_, _, null) => ConversionNames.Select(static name => new NamedValue { Name = name, Text = null }),
            (_, _, { Conversions: { } conversions }) => ConversionNames.Zip([conversions.Length, conversions.Area, conversions.Volume, conversions.Angle], (name, quantity) => CreateQuantity(name, quantity, decimalDigitCount)),
            _ => []
        };
    }

    /// <summary>
    ///     Creates the named values that describe an exception.
    /// </summary>
    /// <param name="exception">The exception of a member or a variant.</param>
    /// <returns>The class and the message.</returns>
    public static IEnumerable<NamedValue> CreateException(MemberException exception)
    {
        return [.. CreateText("Exception", TypeName.Format(exception.Type)), .. CreateText("Message", exception.Message)];
    }

    /// <summary>
    ///     Creates the named values that describe a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="supplement">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The named values.</returns>
    public static IEnumerable<NamedValue> CreateValue(InspectedValue value, DetailsSupplement? supplement, int? decimalDigitCount)
    {
        return value switch
        {
            VoidValue => [],
            NumberValue or VectorValue => [CreateRounded("Value", value.Text, NumberText.Round(value, value.Text, decimalDigitCount))],
            QuantityValue quantity => [CreateQuantity("Value", quantity, decimalDigitCount), CreateInternalValue(quantity, decimalDigitCount)],
            ColorValue color when Color.TryParse(color.Hex, out var parsedColor) => CreateColor(color.Hex, parsedColor),
            FileValue file => CreatePath(new PathValue(file.Path)),
            ForgeTypeIdValue typeId => [.. CreateText("Label", typeId.Label), .. CreateText("TypeId", typeId.Id)],
            ImageValue image => [CreateNumber("Size", $"{image.WidthPixels} × {image.HeightPixels} px"), .. CreateClass(supplement, decimalDigitCount)],
            TextValue { IsLong: true } text => [CreateNumber("Length", $"{text.FullLength:N0} characters")],
            ObjectValue => [CreateRounded("Value", value.Text, NumberText.Round(value, value.Text, decimalDigitCount)), .. CreateClass(supplement, decimalDigitCount)],
            CollectionValue collection => [.. CreateText("Value", collection.Text), .. CreateItems(collection, decimalDigitCount)],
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

    /// <summary>
    ///     Creates a named value with a quantity.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="quantity">The quantity.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The named value.</returns>
    public static NamedValue CreateQuantity(string name, QuantityValue quantity, int? decimalDigitCount)
    {
        return CreateRounded(name, quantity.Text, NumberText.Round(quantity, quantity.Text, decimalDigitCount));
    }

    /// <summary>
    ///     Creates a named value with several quantities.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="quantities">The quantities.</param>
    /// <param name="separator">The text between two quantities.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The named value. The unit follows the last number if all quantities have the same one.</returns>
    public static NamedValue CreateQuantities(string name, IReadOnlyList<QuantityValue> quantities, string separator, int? decimalDigitCount)
    {
        return CreateRounded(name, NumberText.JoinQuantities(quantities, separator, digitCount: null), NumberText.JoinQuantities(quantities, separator, decimalDigitCount));
    }

    /// <summary>
    ///     Creates a named value with rounded numbers.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="completeText">The text with all digits.</param>
    /// <param name="text">The text with the rounded numbers.</param>
    /// <returns>The named value.</returns>
    public static NamedValue CreateRounded(string name, string completeText, string text)
    {
        return new NamedValue { Name = name, Text = text, CompleteText = text == completeText ? null : completeText };
    }

    private static IEnumerable<NamedValue> CreateSummary(Distribution distribution, int? decimalDigitCount)
    {
        yield return CreateNumber("Values", $"{distribution.ValueCount:N0}");

        if (distribution.Numbers is not { NumberCount: > 1 } numbers)
        {
            yield break;
        }

        yield return CreateRounded("Minimum", numbers.Format(numbers.Minimum, digitCount: null), numbers.Format(numbers.Minimum, decimalDigitCount));
        yield return CreateRounded("Maximum", numbers.Format(numbers.Maximum, digitCount: null), numbers.Format(numbers.Maximum, decimalDigitCount));
        yield return CreateRounded("Average", numbers.Format(numbers.Average, digitCount: null), numbers.FormatResult(numbers.Average, decimalDigitCount));
        yield return CreateRounded("Sum", numbers.Format(numbers.Sum, digitCount: null), numbers.FormatResult(numbers.Sum, decimalDigitCount));
    }

    private static IEnumerable<NamedValue> CreateResult(InspectedMember member, DetailsSupplement? supplement, int? decimalDigitCount)
    {
        return member switch
        {
            { State: MemberState.Pending } => [new NamedValue { Name = "Value", Text = null }],
            { State: MemberState.Failed, Exception: { } exception } => CreateException(exception),
            { State: MemberState.Evaluated, Value: { } value } => CreateValue(value, supplement, decimalDigitCount),
            _ => []
        };
    }

    // The declared type is often a base class, and a cast in the code requires the class of the object
    private static IEnumerable<NamedValue> CreateClass(DetailsSupplement? supplement, int? decimalDigitCount)
    {
        return supplement switch
        {
            null => [new NamedValue { Name = "Class", Text = null }],
            { Object: { } inspectedObject } => [.. CreateText("Class", TypeName.Format(inspectedObject.Type)), .. ShapeValues.Create(inspectedObject, supplement, decimalDigitCount)],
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

    private static IEnumerable<NamedValue> CreateItems(CollectionValue collection, int? decimalDigitCount)
    {
        return collection.FirstItems.Any(static item => item.Length > 0) ? [CreateRounded("Contains", FormatItems(collection, digitCount: null), FormatItems(collection, decimalDigitCount))] : [];
    }

    private static string FormatItems(CollectionValue collection, int? digitCount)
    {
        var items = NumberText.JoinItems(collection, digitCount);

        return collection.ItemCount > collection.FirstItems.Count ? $"{items}, …" : items;
    }

    // A parameter belongs to an element, and no class declares it
    private static IEnumerable<NamedValue> CreateDeclaration(InspectedMember member)
    {
        return member.Kind is MemberKind.Parameter
            ? [.. CreateText("Group", member.Group), .. CreateText("Access", member.CanWrite ? "Writable" : "Read-only")]
            : CreateText("Declared in", TypeName.Format(member.DeclaringType));
    }

    private static IEnumerable<NamedValue> CreatePreviousValue(InspectedMember member, string? text, int? decimalDigitCount)
    {
        return member.Value is { } value && text is not null ? [CreateRounded("Previous value", text, NumberText.RoundPrevious(value, text, decimalDigitCount))] : CreateText("Previous value", text);
    }

    private static NamedValue CreateInternalValue(QuantityValue quantity, int? decimalDigitCount)
    {
        var text = quantity.InternalValue.ToString(CultureInfo.InvariantCulture);

        return CreateRounded("Internal units", text, NumberText.Round(text, decimalDigitCount));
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
