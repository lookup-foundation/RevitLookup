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

using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Contracts.Inspection.Members;

/// <summary>
///     Represents a member of an object.
/// </summary>
public sealed record InspectedMember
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
    ///     Gets or initializes the group of a parameter in the language of Revit, or <see langword="null" /> for another member.
    /// </summary>
    public string? Group { get; init; }

    /// <summary>
    ///     Gets or initializes the identifier of a parameter in the Revit API, for example <c>CURVE_ELEM_LENGTH</c>.
    /// </summary>
    /// <value>
    ///     The name in the enumeration <c>BuiltInParameter</c>, or <see langword="null" /> for a shared parameter, a project parameter, a family parameter, and another member.
    /// </value>
    public string? BuiltInParameter { get; init; }

    /// <summary>
    ///     Gets or initializes the GUID of a shared parameter whose name belongs to several parameters of the element.
    /// </summary>
    /// <value>
    ///     The GUID that selects the parameter in a path, or <see langword="null" /> if the identifier or the name is sufficient.
    /// </value>
    public Guid? Guid { get; init; }

    /// <summary>
    ///     Gets or initializes the full name of the class that declares the member.
    /// </summary>
    public required string DeclaringType { get; init; }

    /// <summary>
    ///     Gets or initializes the full name of the declared type of the value.
    /// </summary>
    public required string ReturnType { get; init; }

    /// <summary>
    ///     Gets or initializes the modifiers of the member, or <see langword="null" /> for a public instance member.
    /// </summary>
    public IReadOnlyList<MemberModifier>? Attributes { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the member accepts a new value.
    /// </summary>
    public required bool CanWrite { get; init; }

    /// <summary>
    ///     Gets or initializes the names of the type parameters of a generic method, for example <c>TEnum</c>, or <see langword="null" /> for another member.
    /// </summary>
    /// <remarks>Only a C# script can call a generic method.</remarks>
    public IReadOnlyList<string>? TypeParameters { get; init; }

    /// <summary>
    ///     Gets or initializes the parameters of a method, or <see langword="null" /> if the member has none.
    /// </summary>
    public IReadOnlyList<MemberParameter>? Parameters { get; init; }

    /// <summary>
    ///     Gets or initializes the names that the member accepts, or <see langword="null" /> if the declared type isn't an enumeration.
    /// </summary>
    public IReadOnlyList<string>? Options { get; init; }

    /// <summary>
    ///     Gets or initializes the state of the value.
    /// </summary>
    public required MemberState State { get; init; }

    /// <summary>
    ///     Gets or initializes the value, or <see langword="null" /> if the state isn't <see cref="MemberState.Evaluated" />.
    /// </summary>
    public InspectedValue? Value { get; init; }

    /// <summary>
    ///     Gets or initializes the exception of the member, or <see langword="null" /> if the state isn't <see cref="MemberState.Failed" />.
    /// </summary>
    public MemberExceptionInfo? Exception { get; init; }

    /// <summary>
    ///     Gets or initializes the time of the call, or <see langword="null" /> if the member wasn't called.
    /// </summary>
    public double? ComputationMilliseconds { get; init; }

    /// <summary>
    ///     Gets or initializes the memory that the call allocated, or <see langword="null" /> if the member wasn't called.
    /// </summary>
    public long? AllocatedBytes { get; init; }
}
