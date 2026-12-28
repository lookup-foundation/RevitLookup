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

using RevitLookup.Descriptors.Actions;
using RevitLookup.Descriptors.Documents;
using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors;

/// <summary>
///     Represents the commands of the Revit API.
/// </summary>
/// <remarks>The commands work in Revit without its interface.</remarks>
internal static class RevitActions
{
    /// <summary>
    ///     Gets the commands of the types of <c>RevitAPI.dll</c>.
    /// </summary>
    public static ActionMap<Document> Default { get; } = new ActionMapBuilder<Document>()
        .Add(new DeleteElementAction())
        .Add(new CheckModelAction())
        .Add(new CheckRuleAction())
        .Build();
}
