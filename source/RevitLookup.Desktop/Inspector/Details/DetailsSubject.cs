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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents the content that the pane describes.
/// </summary>
internal closed record DetailsSubject
{
    /// <summary>
    ///     Gets the number of the changes of the units before the description.
    /// </summary>
    /// <remarks>Two descriptions of one object in different units have different subjects.</remarks>
    public int UnitsRevision { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the list doesn't contain all data of the pane.
    /// </summary>
    public bool HasUnreadData => this switch
    {
        MemberSubject member => member.ValueId is not null || member.ConvertibleNumber is not null || member.HasCutText,
        ObjectSubject { Object.Exception: not null } => false,
        ObjectSubject item => item.IsListItem || item.Object.PreviewKind is not (null or PreviewKind.UnknownFutureValue),
        CollectionSubject collection => collection.Target is not ValuesTarget,
        SetSubject or ComparedMemberSubject => false
    };

    /// <summary>
    ///     Finds the number whose unit the Revit API doesn't return.
    /// </summary>
    /// <param name="type">The full name of the type of the value.</param>
    /// <param name="value">The value, or <see langword="null" />.</param>
    /// <returns>The number, or <see langword="null" /> for zero and for another value.</returns>
    protected static double? FindConvertibleNumber(string type, InspectedValue? value)
    {
        return type is "System.Double" && value is NumberValue { Value: not 0 and var number } && double.IsFinite(number) ? number : null;
    }
}

/// <summary>
///     Represents a member of the open object.
/// </summary>
internal sealed record MemberSubject : DetailsSubject
{
    /// <summary>
    ///     Gets the identifier of the open object.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets the member with its value.
    /// </summary>
    public required InspectedMember Member { get; init; }

    /// <summary>
    ///     Gets the member without a value.
    /// </summary>
    public required InspectedMember Declaration { get; init; }

    /// <summary>
    ///     Gets a value indicating whether Revit rejected the last evaluation outside a transaction.
    /// </summary>
    public bool IsTransactionRequired { get; init; }

    /// <summary>
    ///     Gets the value before the last reading if it was different, or <see langword="null" />.
    /// </summary>
    public string? PreviousText { get; init; }

    /// <summary>
    ///     Gets the identifier of the object or the image that the member returned, or <see langword="null" />.
    /// </summary>
    public string? ValueId => Member.Value is ObjectValue or ImageValue ? Member.Value.ObjectId : null;

    /// <summary>
    ///     Gets the number whose unit the Revit API doesn't return, or <see langword="null" /> for zero and for another value.
    /// </summary>
    public double? ConvertibleNumber => FindConvertibleNumber(Member.ReturnType, Member.Value);

    /// <summary>
    ///     Gets a value indicating whether the list received only the start of a text.
    /// </summary>
    public bool HasCutText { get; init; }
}

/// <summary>
///     Represents the open object or an object of a list.
/// </summary>
internal sealed record ObjectSubject : DetailsSubject
{
    /// <summary>
    ///     Gets the object.
    /// </summary>
    public required InspectedObject Object { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the object is a row of a list, which has no commands of the object.
    /// </summary>
    public bool IsListItem { get; init; }

    /// <summary>
    ///     Gets the number, the key, or the name of an item in its collection, or <see langword="null" /> if the pane describes the object itself.
    /// </summary>
    /// <remarks>The pane shows the item as a member with this name. An element has its own name, its ID, and its picture, therefore the pane describes the element itself.</remarks>
    public string? ItemName { get; init; }

    /// <summary>
    ///     Gets the number of an item whose unit the Revit API doesn't return, or <see langword="null" /> for zero and for another value.
    /// </summary>
    public double? ConvertibleNumber => ItemName is null ? null : FindConvertibleNumber(Object.Type, Object.Value);
}

/// <summary>
///     Represents the open collection.
/// </summary>
/// <param name="Target">The collection.</param>
internal sealed record CollectionSubject(InspectorTarget Target) : DetailsSubject;

/// <summary>
///     Represents a set of objects with their values.
/// </summary>
/// <param name="Overview">The description of the set.</param>
internal sealed record SetSubject(SetOverview Overview) : DetailsSubject;

/// <summary>
///     Represents a member of a set.
/// </summary>
/// <param name="Row">The member.</param>
/// <param name="Distribution">The values of the objects. A reading replaces them.</param>
internal sealed record ComparedMemberSubject(ComparedMemberRow Row, Distribution Distribution) : DetailsSubject;
