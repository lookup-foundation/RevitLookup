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
///     Represents a class of the Revit API with identifiers.
/// </summary>
public sealed record IdentifierClass
{
    /// <summary>
    ///     Gets or initializes the name of the class, for example <c>BuiltInParameter</c> or <c>UnitTypeId</c>.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the identifiers in the order of the class. Two names can have the same value.
    /// </summary>
    public required IReadOnlyList<ApiIdentifier> Identifiers { get; init; }
}
