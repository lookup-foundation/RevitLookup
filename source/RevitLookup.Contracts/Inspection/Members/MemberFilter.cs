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

namespace RevitLookup.Contracts.Inspection.Members;

/// <summary>
///     Represents the members that a list contains in addition to the public instance properties, methods, and events.
/// </summary>
public sealed record MemberFilter
{
    /// <summary>
    ///     Gets a value indicating whether the list contains fields.
    /// </summary>
    public bool IncludeFields { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the list contains private members.
    /// </summary>
    public bool IncludePrivateMembers { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the list contains the members of <see cref="object" />.
    /// </summary>
    public bool IncludeRootMembers { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the list contains static members.
    /// </summary>
    public bool IncludeStaticMembers { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the list contains disabled members and methods that require arguments.
    /// </summary>
    public bool IncludeUnsupported { get; init; }
}
