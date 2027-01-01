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

using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents a row or a step with the data that describes it.
/// </summary>
/// <param name="Source">The row or the step, or <see langword="null" /> if the window has no object.</param>
/// <param name="Subject">The data of the list, or <see langword="null" /> if Revit hasn't returned it.</param>
/// <param name="AdditionalDetails">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
internal sealed record DetailsDescription(object? Source, DetailsSubject? Subject, AdditionalDetails? AdditionalDetails)
{
    /// <summary>
    ///     Gets a value indicating whether Revit returned all data.
    /// </summary>
    public bool IsComplete => AdditionalDetails is not null && Subject is not MemberSubject { Member.State: MemberState.Pending };
}
