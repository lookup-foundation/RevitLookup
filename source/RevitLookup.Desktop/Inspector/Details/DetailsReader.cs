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

using Avalonia;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Reads the data of the pane that the list doesn't contain.
/// </summary>
/// <param name="objectReader">The requests to Revit.</param>
internal sealed class DetailsReader(ObjectReader objectReader)
{
    /// <summary>
    ///     The largest number of pixels that the pane requests for an image.
    /// </summary>
    /// <remarks>The place of a picture is 276 × 158 in the default width of the pane. At a scale of 200 %, a screen has two pixels for each unit.</remarks>
    private static readonly PixelSize MaxImageSize = new(2 * 276, 2 * 158);

    /// <summary>
    ///     Reads the data of a subject.
    /// </summary>
    /// <param name="subject">The subject.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the data.
    /// </returns>
    /// <remarks>The requests read only the object, the collection, or the value of the member.</remarks>
    public Task<AdditionalDetails> ReadAsync(DetailsSubject subject, CancellationToken cancellationToken)
    {
        return subject switch
        {
            MemberSubject { ValueId: { } valueId } => ReadObjectAsync(valueId, cancellationToken),
            MemberSubject { ConvertibleNumber: { } number } member => ReadConversionsAsync(member.ObjectId, number, cancellationToken),
            ObjectSubject { ConvertibleNumber: { } number } item => ReadNumberAsync(item.Object.ObjectId, number, cancellationToken),
            ObjectSubject { IsListItem: true } item => ReadObjectAsync(item.Object.ObjectId, cancellationToken),
            ObjectSubject { Object.Value.HasUnits: true, UnitsRevision: > 0 } item => ReadObjectAsync(item.Object.ObjectId, cancellationToken),
            ObjectSubject item => ReadPreviewAsync(new AdditionalDetails { Object = item.Object }, cancellationToken),
            CollectionSubject collection => ReadObjectAsync(collection.Target.ObjectIds[0], cancellationToken),
            _ => Task.FromResult(AdditionalDetails.Empty)
        };
    }

    private async Task<AdditionalDetails> ReadObjectAsync(string objectId, CancellationToken cancellationToken)
    {
        var inspectedObject = (await objectReader.DescribeAsync([objectId], cancellationToken))[0];

        return await ReadPreviewAsync(new AdditionalDetails { Object = inspectedObject }, cancellationToken);
    }

    private async Task<AdditionalDetails> ReadNumberAsync(string objectId, double number, CancellationToken cancellationToken)
    {
        var additionalDetails = await ReadObjectAsync(objectId, cancellationToken);

        return additionalDetails with { Conversions = await objectReader.ConvertAsync(objectId, number, cancellationToken) };
    }

    private async Task<AdditionalDetails> ReadConversionsAsync(string objectId, double number, CancellationToken cancellationToken)
    {
        return new AdditionalDetails { Conversions = await objectReader.ConvertAsync(objectId, number, cancellationToken) };
    }

    private async Task<AdditionalDetails> ReadPreviewAsync(AdditionalDetails additionalDetails, CancellationToken cancellationToken)
    {
        return additionalDetails.Object is { PreviewKind: not (null or PreviewKind.UnknownFutureValue) } inspectedObject
            ? additionalDetails with { Preview = await objectReader.GetPreviewAsync(inspectedObject.ObjectId, MaxImageSize, cancellationToken) }
            : additionalDetails;
    }
}
