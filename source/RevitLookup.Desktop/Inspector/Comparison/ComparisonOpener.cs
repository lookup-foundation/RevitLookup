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

using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Creates the next steps of the breadcrumbs for the objects, the parts, and the values of a set.
/// </summary>
/// <param name="set">The set.</param>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="session">The session with the open documents.</param>
internal sealed class ComparisonOpener(ItemsTarget set, ObjectReader objectReader, OpenObjects openObjects, RevitSession session)
{
    /// <summary>
    ///     Creates the step of an object.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <returns>The content of the step.</returns>
    public ObjectTarget CreateObject(ItemRow row)
    {
        // Only the objects of a collection have a path
        var isCollection = set is CollectionTarget;

        return new ObjectTarget
        {
            ObjectId = row.ObjectId,
            Name = row.Item is { } item ? InspectorTarget.GetName(item) : row.Name,
            DocumentId = row.Item?.Element?.DocumentId,
            Code = isCollection ? set.Code?.CreateItem(row.Index, collection: null) : null,
            HasPath = isCollection && set.HasPath
        };
    }

    /// <summary>
    ///     Creates the step of a part of the objects.
    /// </summary>
    /// <param name="rows">The objects.</param>
    /// <param name="name">The name of the step.</param>
    /// <param name="comparison">The values of the set, or <see langword="null" /> if the next step reads them again.</param>
    /// <returns>The content of the step, or <see langword="null" /> if the part is empty.</returns>
    public static InspectorTarget? CreatePart(IReadOnlyList<ItemRow> rows, string name, ObjectComparison? comparison)
    {
        switch (rows)
        {
            case []:
                return null;
            case [{ Item: { } item } row]:
                return new ObjectTarget { ObjectId = row.ObjectId, Name = InspectorTarget.GetName(item) };
        }

        // The objects of a part can have more common members than the whole set
        var canReuse = comparison is { HasOtherMembers: false } && rows.All(row => comparison.IsRead(row.Index));

        return new SelectionTarget
        {
            SelectedIds = [..rows.Select(row => row.ObjectId)],
            Name = name,
            IsFiltered = true,
            Comparison = canReuse ? comparison!.CreateSubset([..rows.Select(row => row.Index)]) : null
        };
    }

    /// <summary>
    ///     Reads a value of an object and opens it.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <param name="member">The member with the value.</param>
    /// <param name="open">The function that opens the step of the value.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    /// <remarks>The comparison contains no identifiers of the values.</remarks>
    public async Task OpenValueAsync(ItemRow row, ComparedRow member, Action<InspectorTarget> open, CancellationToken cancellationToken)
    {
        if (row.Item is not { } item)
        {
            return;
        }

        var documentId = item.Element?.DocumentId;
        var valueIds = Array.Empty<string>();

        try
        {
            var value = (await objectReader.ReadAsync(row.ObjectId, [member.Path], cancellationToken))[0];
            valueIds = value.Value?.ObjectId is { } valueId ? [valueId] : [];
            var target = InspectorTarget.Create(value, code: null, CopiedObject.Create(item, session, documentId, hasPath: false, source: null));

            if (target is null)
            {
                var inspectedObject = await objectReader.OpenAsync($"{item.Path}.{member.Path}", documentId, cancellationToken);
                valueIds = [inspectedObject.ObjectId];
                target = new ObjectTarget { ObjectId = inspectedObject.ObjectId, Name = member.Name };
            }

            open(target with { DocumentId = documentId });
        }
        finally
        {
            openObjects.Release(valueIds);
        }
    }
}
