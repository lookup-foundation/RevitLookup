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

namespace RevitLookup.Desktop.Deletion;

/// <summary>
///     Defines a contract that asks a person before the deletion of elements.
/// </summary>
internal interface IDeletionDialog
{
    /// <summary>
    ///     Shows the elements and waits for the decision.
    /// </summary>
    /// <param name="elements">At least one element.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result is <see langword="true" /> if the person confirmed the deletion; otherwise, <see langword="false" />.
    /// </returns>
    Task<bool> ConfirmAsync(IReadOnlyList<InspectedObject> elements);
}
