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
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector;

namespace RevitLookup.Desktop.Deletion;

/// <summary>
///     Deletes elements after a confirmation.
/// </summary>
/// <param name="dialog">The dialog with the question.</param>
/// <param name="objectReader">The requests to Revit.</param>
internal sealed class ElementDeletion(IDeletionDialog dialog, ObjectReader objectReader)
{
    /// <summary>
    ///     Asks a person and starts the deletion of the elements in one transaction.
    /// </summary>
    /// <param name="objects">The objects of the selected rows. The method ignores the objects that Revit can't delete.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous question.
    ///     The task result contains the running deletion, or <see langword="null" /> if the objects have no element or the person canceled the dialog.
    /// </returns>
    /// <remarks>If Revit rejects the deletion of one element, the model has all of them.</remarks>
    public async Task<Task?> StartAsync(IReadOnlyList<InspectedObject> objects, CancellationToken cancellationToken)
    {
        InspectedObject[] elements = [..objects.Where(static inspectedObject => inspectedObject.IsDeletable).DistinctBy(static inspectedObject => inspectedObject.Element)];

        if (elements.Length == 0 || !await dialog.ConfirmAsync(elements))
        {
            return null;
        }

        return objectReader.DeleteAsync([..elements.Select(static element => element.ObjectId)], cancellationToken);
    }
}
