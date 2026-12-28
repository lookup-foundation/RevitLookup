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

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Identifies a member among the members of all types.
/// </summary>
internal sealed record MemberKey
{
    /// <summary>
    ///     Gets the kind of the member.
    /// </summary>
    public required MemberKind Kind { get; init; }

    /// <summary>
    ///     Gets the full name of the type that declares the member.
    /// </summary>
    public required string DeclaringType { get; init; }

    /// <summary>
    ///     Gets the name with the types of the parameters. A parameter of an element has its path instead, because an element can have several parameters with one name.
    /// </summary>
    public required string Title { get; init; }
}
