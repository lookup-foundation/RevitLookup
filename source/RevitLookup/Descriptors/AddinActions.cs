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

using Autodesk.Revit.DB;
using RevitLookup.Descriptors.Actions;

namespace RevitLookup.Descriptors;

/// <summary>
///     Represents the commands of all types that the add-in reads.
/// </summary>
internal static class AddinActions
{
    /// <summary>
    ///     Gets the commands that require the interface of Revit and then the commands of the Revit API.
    /// </summary>
    public static ActionMap<Document> Default { get; } = ActionMap<Document>.Combine(RevitUiActions.Default, RevitActions.Default);
}
