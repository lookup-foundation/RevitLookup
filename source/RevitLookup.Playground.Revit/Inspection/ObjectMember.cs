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
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.RevitApi;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Represents a member with the state that a descriptor gives it before the call.
/// </summary>
internal sealed record ObjectMember
{
    /// <summary>
    ///     The full name of the class from which every other class derives.
    /// </summary>
    public const string RootTypeName = "System.Object";

    /// <summary>
    ///     Gets or initializes the declaration of the member.
    /// </summary>
    public required ApiMember Declaration { get; init; }

    /// <summary>
    ///     Gets or initializes the full name of the class that declares the member.
    /// </summary>
    public required string DeclaringType { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the class declares only static members.
    /// </summary>
    /// <remarks>Every list of such a class contains its static members.</remarks>
    public bool BelongsToStaticClass { get; init; }

    /// <summary>
    ///     Gets or initializes the state before the call.
    /// </summary>
    public required MemberState State { get; init; }

    /// <summary>
    ///     Gets or initializes the description for the clients.
    /// </summary>
    public required InspectedMember Description { get; init; }

    /// <summary>
    ///     Gets or initializes the parameter of the element, or <see langword="null" /> if the class declares the member.
    /// </summary>
    public SampleParameter? Parameter { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether Revit requires a transaction for the call.
    /// </summary>
    public bool ChangesDocument { get; init; }

    /// <summary>
    ///     Determines whether a list with the specified filter contains the member.
    /// </summary>
    /// <param name="filter">The filter.</param>
    /// <returns><see langword="true" /> if the list contains the member; otherwise, <see langword="false" />.</returns>
    public bool Matches(MemberFilter filter)
    {
        return (Declaration.Kind is not MemberKind.Field || filter.IncludeFields)
               && (!Declaration.IsPrivate || filter.IncludePrivateMembers)
               && (DeclaringType != RootTypeName || filter.IncludeRootMembers)
               && (!Declaration.IsStatic || BelongsToStaticClass || filter.IncludeStaticMembers)
               && (State is not (MemberState.Disabled or MemberState.ArgumentsRequired) || filter.IncludeUnsupported);
    }
}
