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
using System.Windows.Input;
using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Members;
using ColorValue = LookupFoundation.UI.Avalonia.Inspection.ColorValue;
using NullValue = LookupFoundation.UI.Avalonia.Inspection.NullValue;
using QuantityValue = LookupFoundation.UI.Avalonia.Inspection.QuantityValue;
using TextValue = LookupFoundation.UI.Avalonia.Inspection.TextValue;
using VectorValue = LookupFoundation.UI.Avalonia.Inspection.VectorValue;

namespace RevitLookup.Desktop.Inspector.Values;

/// <summary>
///     Converts the values of the contract to the values that the window shows.
/// </summary>
/// <remarks>The conversion depends only on the kind of a value and never on a type of the Revit API.</remarks>
internal static class ValueFormatter
{
    private static readonly RelayCommand DisabledCommand = new(static () => { }, static () => false);
    private static readonly StateValue Pending = new(string.Empty);
    private static readonly StateValue Deferred = new("Not evaluated", "The call can change the model or take a long time. Revit rejects a change outside a transaction.");
    private static readonly StateValue TransactionRequired = new("Transaction required", "The call changes the model. Evaluate it in a transaction.");
    private static readonly StateValue ArgumentsRequired = new("Not evaluated", "The method requires the values of its parameters.");
    private static readonly AbsentValue Disabled = new() { Name = "disabled", Detail = "The call breaks the object or Revit." };
    private static readonly AbsentValue DisabledEnumerator = new() { Name = "disabled", Detail = "The method returns only the items of the collection." };
    private static readonly AbsentValue Void = new() { Name = "no return value", Detail = "The method returned nothing." };
    private static readonly AbsentValue Unknown = new() { Name = "unknown", Detail = "Update RevitLookup to see this value." };

    /// <summary>
    ///     Converts a member to the value that its row shows.
    /// </summary>
    /// <param name="content">The member, the command that opens its value, and the number of digits.</param>
    /// <returns>The value.</returns>
    public static FormattedValue Format(MemberContent content)
    {
        var member = content.Member;

        return member.State switch
        {
            MemberState.Pending => Pending,
            MemberState.Evaluated when member.Value is not null => Format(member.Value, content.OpenCommand, content.DecimalDigitCount),
            MemberState.Deferred => content.IsTransactionRequired ? TransactionRequired : Deferred,
            MemberState.ArgumentsRequired => FormatRequirement(member),
            MemberState.Disabled => FormatDisabled(member),
            MemberState.Failed when member.Exception is not null => Format(member.Exception),
            _ => Unknown
        };
    }

    /// <summary>
    ///     Converts a value of Revit to the value that a row shows.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="openCommand">The command that opens the value.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The value.</returns>
    public static FormattedValue Format(InspectedValue value, ICommand openCommand, int? decimalDigitCount)
    {
        return value switch
        {
            Contracts.Inspection.Values.NullValue nullValue => new NullValue(ConvertShape(nullValue.Shape)),
            VoidValue => Void,
            Contracts.Inspection.Values.TextValue text => ConvertText(text),
            BooleanValue boolean => new FlagValue(boolean.Value),
            NumberValue number => new TextValue(NumberText.Round(number, number.Text, decimalDigitCount)),
            Contracts.Inspection.Values.QuantityValue quantity => FormatQuantity(quantity, NumberText.Round(quantity, quantity.Text, decimalDigitCount)),
            Contracts.Inspection.Values.VectorValue vector => FormatVector(NumberText.Round(vector, vector.Text, decimalDigitCount)),
            Contracts.Inspection.Values.ColorValue color => Color.TryParse(color.Hex, out var parsedColor) ? new ColorValue(parsedColor) : new TextValue(color.Text),
            EnumValue enumeration => new TextValue(enumeration.Text),
            FileValue file => new PathValue(file.Path),
            ForgeTypeIdValue { Label.Length: > 0 } typeId => new LabelValue { Label = typeId.Label, Id = typeId.Id },
            ForgeTypeIdValue typeId => new TextValue(typeId.Id),
            InvalidElementIdValue elementId => new AbsentValue { Name = "no element", Detail = $"ElementId.InvalidElementId ({elementId.Text})" },
            ImageValue image => new PictureValue { Width = image.WidthPixels, Height = image.HeightPixels },
            ObjectValue item => new LinkValue(NumberText.Round(item, item.Text, decimalDigitCount), Detail: null, openCommand),
            CollectionValue { ItemCount: 0 } => new AbsentValue { Name = value.Text },
            CollectionValue collection => new LinkValue(collection.Text, NumberText.JoinItems(collection, decimalDigitCount), openCommand),
            UnknownValue unknown => new TextValue(unknown.Text)
        };
    }

    /// <summary>
    ///     Converts an exception of Revit to the value that a row shows.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The value with the name of the class without its namespace.</returns>
    public static ErrorValue Format(MemberException exception)
    {
        return new ErrorValue(TypeName.Shorten(exception.Type), exception.Message);
    }

    /// <summary>
    ///     Creates the text of a member for a place where the value isn't a link.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The text of the value, the type of the exception, or the state.</returns>
    public static string FormatText(InspectedMember member, int? decimalDigitCount)
    {
        return GetText(Format(new MemberContent(member, DisabledCommand, decimalDigitCount)));
    }

    /// <summary>
    ///     Returns the text of a value for a place where the value isn't a link.
    /// </summary>
    /// <param name="value">The value, or <see langword="null" />.</param>
    /// <returns>The text, the type of the exception, or <see langword="null" /> without a value.</returns>
    [return: NotNullIfNotNull(nameof(value))]
    public static string? GetText(FormattedValue? value)
    {
        return value is ErrorValue error ? error.Type : value?.Text;
    }

    /// <summary>
    ///     Explains why a member has no value.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="isTransactionRequired"><see langword="true" /> if Revit rejected the last evaluation outside a transaction; otherwise, <see langword="false" />.</param>
    /// <returns>The explanation, or <see langword="null" /> if the member has a value or an exception.</returns>
    public static string? Explain(InspectedMember member, bool isTransactionRequired)
    {
        FormattedValue? state = member.State switch
        {
            MemberState.Pending or MemberState.Failed => null,
            MemberState.Evaluated when member.Value is VoidValue => Void,
            MemberState.Evaluated when member.Value is not (null or UnknownValue) => null,
            MemberState.Deferred => isTransactionRequired ? TransactionRequired : Deferred,
            MemberState.ArgumentsRequired => FormatRequirement(member),
            MemberState.Disabled => FormatDisabled(member),
            _ => Unknown
        };

        return state switch
        {
            StateValue stateValue => stateValue.Reason,
            AbsentValue absentValue => absentValue.Detail,
            _ => null
        };
    }

    private static FormattedValue FormatRequirement(InspectedMember member)
    {
        return member.Limitation is { } limitation ? new AbsentValue { Name = member is { Kind: MemberKind.Property, HasParameters: false } ? "write-only" : "not supported", Detail = limitation } : ArgumentsRequired;
    }

    private static AbsentValue FormatDisabled(InspectedMember member)
    {
        return member.IsEnumerator ? DisabledEnumerator : Disabled;
    }

    // A text of spaces without quotation marks looks like an empty cell
    private static TextValue ConvertText(Contracts.Inspection.Values.TextValue value)
    {
        var text = value.Length > value.Text.Length ? $"{value.Text}…" : value.Text;

        return new TextValue(value.Text.Length > 0 && string.IsNullOrWhiteSpace(value.Text) ? $"\"{text}\"" : text);
    }

    private static NullValueKind ConvertShape(NullShape shape)
    {
        return shape switch
        {
            NullShape.Text => NullValueKind.Text,
            NullShape.Color => NullValueKind.Color,
            _ => NullValueKind.Object
        };
    }

    // The notation of some units contains no separate number, for example feet and fractional inches
    private static FormattedValue FormatQuantity(Contracts.Inspection.Values.QuantityValue quantity, string text)
    {
        var unit = $" {quantity.Unit}";

        return text.EndsWith(unit, StringComparison.Ordinal) ? new QuantityValue(text[..^unit.Length], quantity.Unit) : new TextValue(text);
    }

    private static FormattedValue FormatVector(string text)
    {
        return text.Split(", ") is [var x, var y, var z] ? new VectorValue(x, y, z) : new TextValue(text);
    }
}
