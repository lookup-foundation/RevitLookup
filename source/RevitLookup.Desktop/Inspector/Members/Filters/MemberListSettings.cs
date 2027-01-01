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

namespace RevitLookup.Desktop.Inspector.Members.Filters;

/// <summary>
///     Represents the filter and the order of the members in the next window.
/// </summary>
internal sealed record MemberListSettings
{
    /// <summary>
    ///     The name of the file with these settings.
    /// </summary>
    public const string FileName = "MemberList.json";

    /// <summary>
    ///     Gets a value indicating whether the names set the order in place of the classes.
    /// </summary>
    public bool IsAlphabetical { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the order is reversed.
    /// </summary>
    public bool IsReversed { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the list contains fields.
    /// </summary>
    public bool HasFields { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the list contains the members of <see cref="object" />.
    /// </summary>
    public bool HasRootMembers { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the list contains methods that require arguments.
    /// </summary>
    public bool HasMethodsWithParameters { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the list contains non-public members.
    /// </summary>
    public bool HasPrivateMembers { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the list contains static members.
    /// </summary>
    /// <value>Defaults to <see langword="true" />.</value>
    public bool HasStaticMembers { get; init; } = true;
}
