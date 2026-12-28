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

using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Reads the data of the pane that the list doesn't contain.
/// </summary>
/// <param name="objectReader">The requests to Revit.</param>
internal sealed class DetailsReader(ObjectReader objectReader)
{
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
    public Task<DetailsSupplement> ReadAsync(DetailsSubject subject, CancellationToken cancellationToken)
    {
        return subject switch
        {
            MemberSubject { ValueId: { } valueId } => ReadObjectAsync(valueId, cancellationToken),
            MemberSubject { HasCutText: true } member => ReadTextAsync(member, cancellationToken),
            ObjectSubject { IsListItem: true } item => ReadObjectAsync(item.Object.ObjectId, cancellationToken),
            ObjectSubject item => ReadPreviewAsync(new DetailsSupplement { Object = item.Object }, cancellationToken),
            CollectionSubject collection => ReadObjectAsync(collection.Target.ObjectId, cancellationToken),
            _ => Task.FromResult(DetailsSupplement.Empty)
        };
    }

    private async Task<DetailsSupplement> ReadObjectAsync(string objectId, CancellationToken cancellationToken)
    {
        var inspectedObject = (await objectReader.DescribeAsync([objectId], cancellationToken))[0];

        return await ReadPreviewAsync(new DetailsSupplement { Object = inspectedObject }, cancellationToken);
    }

    private async Task<DetailsSupplement> ReadPreviewAsync(DetailsSupplement supplement, CancellationToken cancellationToken)
    {
        return supplement.Object is { PreviewKind: not (null or PreviewKind.UnknownFutureValue) } inspectedObject
            ? supplement with { Preview = await objectReader.GetPreviewAsync(inspectedObject.ObjectId, cancellationToken) }
            : supplement;
    }

    private async Task<DetailsSupplement> ReadTextAsync(MemberSubject subject, CancellationToken cancellationToken)
    {
        var textLength = ((TextValue)subject.Member.Value!).FullLength;

        return new DetailsSupplement { Text = await objectReader.ReadTextAsync(subject.ObjectId, subject.Declaration.Path, textLength, cancellationToken) };
    }
}
