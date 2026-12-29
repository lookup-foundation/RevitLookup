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

namespace RevitLookup.Playground.Revit.RevitApi;

/// <summary>
///     Represents a member of a type in the Revit API.
/// </summary>
internal sealed record ApiMember
{
    /// <summary>
    ///     Gets or initializes the kind of the member.
    /// </summary>
    public required MemberKind Kind { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the member.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the full name of the declared type, or <see langword="null" /> for a value of an enumeration.
    /// </summary>
    public string? ReturnType { get; init; }

    /// <summary>
    ///     Gets or initializes the number of a <c>BuiltInParameter</c> or a <c>BuiltInCategory</c>, or <see langword="null" /> for another member.
    /// </summary>
    public string? Value { get; init; }

    /// <summary>
    ///     Gets or initializes the English label of an identifier, or <see langword="null" /> if the documentation of the Revit API contains none.
    /// </summary>
    public string? Label { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the property has a public setter.
    /// </summary>
    public bool CanWrite { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the member belongs to the type.
    /// </summary>
    public bool IsStatic { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the type hides the member from other assemblies.
    /// </summary>
    public bool IsPrivate { get; init; }

    /// <summary>
    ///     Gets or initializes the parameters, or <see langword="null" /> if the member has none.
    /// </summary>
    public IReadOnlyList<ApiParameter>? Parameters { get; init; }

    /// <summary>
    ///     Gets or initializes the first version of Revit with the member, or <see langword="null" /> for the first supported version.
    /// </summary>
    public int? Since { get; init; }

    /// <summary>
    ///     Gets or initializes the last version of Revit with the member, or <see langword="null" /> for the last supported version.
    /// </summary>
    public int? Until { get; init; }

    /// <summary>
    ///     Determines whether the specified version of Revit has the member.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns><see langword="true" /> if the version has the member; otherwise, <see langword="false" />.</returns>
    public bool IsAvailable(int revitVersion)
    {
        return (Since is null || revitVersion >= Since) && (Until is null || revitVersion <= Until);
    }
}
