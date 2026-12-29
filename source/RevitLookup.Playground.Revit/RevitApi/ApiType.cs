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

namespace RevitLookup.Playground.Revit.RevitApi;

/// <summary>
///     Represents a class or an enumeration of the Revit API.
/// </summary>
internal sealed record ApiType
{
    /// <summary>
    ///     Gets or initializes the full name of the type.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the full name of the base class, or <see langword="null" /> if another library declares it.
    /// </summary>
    public string? BaseType { get; init; }

    /// <summary>
    ///     Gets or initializes the members that the type declares.
    /// </summary>
    public required IReadOnlyList<ApiMember> Members { get; init; }
}
