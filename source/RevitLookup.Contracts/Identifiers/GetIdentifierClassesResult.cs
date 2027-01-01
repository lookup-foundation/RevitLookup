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

namespace RevitLookup.Contracts.Identifiers;

/// <summary>
///     Represents the identifiers of the Revit API.
/// </summary>
public sealed record GetIdentifierClassesResult
{
    /// <summary>
    ///     Gets or initializes the classes: <c>BuiltInParameter</c>, <c>BuiltInCategory</c>, and each class with the properties of the type <c>ForgeTypeId</c>.
    /// </summary>
    public required IReadOnlyList<IdentifierClass> Classes { get; init; }
}
