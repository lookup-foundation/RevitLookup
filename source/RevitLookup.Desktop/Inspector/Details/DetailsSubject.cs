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

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents the content that the pane describes.
/// </summary>
internal closed record DetailsSubject
{
    /// <summary>
    ///     Gets a value indicating whether the list doesn't contain all data of the pane.
    /// </summary>
    public bool HasUnreadData => this switch
    {
        MemberSubject member => member.ValueId is not null || member.HasCutText,
        ObjectSubject item => item.IsListItem || item.Object.PreviewKind is not (null or PreviewKind.UnknownFutureValue),
        CollectionSubject => true,
        SelectionSubject => false
    };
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
    ///     Gets the value before the last reading if it was different, or <see langword="null" />.
    /// </summary>
    public string? PreviousText { get; init; }

    /// <summary>
    ///     Gets the identifier of the object that the member returned, or <see langword="null" />.
    /// </summary>
    public string? ValueId => (Member.Value as ObjectValue)?.ObjectId;

    /// <summary>
    ///     Gets a value indicating whether the list received only the start of a text.
    /// </summary>
    /// <remarks>Revit reads only a member without side effects again. An evaluation returns the full text.</remarks>
    public bool HasCutText => Declaration.State is MemberState.Pending && Member.Value is TextValue { IsCut: true };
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
}

/// <summary>
///     Represents the open collection.
/// </summary>
/// <param name="Target">The collection.</param>
internal sealed record CollectionSubject(CollectionTarget Target) : DetailsSubject;

/// <summary>
///     Represents several objects that a person selected.
/// </summary>
/// <param name="Target">The objects.</param>
internal sealed record SelectionSubject(SelectionTarget Target) : DetailsSubject;
