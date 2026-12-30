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

using System.Reflection;
using LookupEngine.Abstractions;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Inspection.Members;
using EngineState = LookupEngine.Abstractions.Enums.MemberState;
using MemberFilter = RevitLookup.Contracts.Inspection.Members.MemberFilter;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Represents the members of an object. Each one is evaluated separately.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="composer">The reader of the objects.</param>
/// <param name="source">The object.</param>
internal sealed class MemberList<TDocument>(ObjectComposer<TDocument> composer, InspectedSource<TDocument> source) where TDocument : class
{
    private List<DecomposedMember>? _allMembers;
    private List<DecomposedMember>? _members;

    /// <summary>
    ///     Gets the object.
    /// </summary>
    public InspectedSource<TDocument> Source => source;

    /// <summary>
    ///     Gets the members that an empty <see cref="MemberFilter" /> selects.
    /// </summary>
    public IReadOnlyList<DecomposedMember> Members => _members ??= composer
        .ListMembers(source.Value, source.Document, new MemberFilter())
        .FindAll(static member => member is { IsRoot: false, IsUnsupported: false });

    /// <summary>
    ///     Gets the members with fields, private members, members of <see cref="object" />, static members, and unsupported members.
    /// </summary>
    public IReadOnlyList<DecomposedMember> AllMembers => _allMembers ??= composer.ListMembers(source.Value, source.Document, MemberCatalog.CompleteFilter);

    /// <summary>
    ///     Finds a member by its name.
    /// </summary>
    /// <param name="name">The name of the member.</param>
    /// <param name="parameterTypes">The full names of the types of the parameters, or <see langword="null" /> for any overload.</param>
    /// <returns>The member of the most derived type without parameters, a member with parameters, or <see langword="null" /> if the object has no such member.</returns>
    /// <remarks>An event of C# has a private field with the same name, and the result is the event.</remarks>
    public DecomposedMember? Find(string name, IReadOnlyList<string>? parameterTypes = null)
    {
        return Find(Members, name, parameterTypes) ?? Find(AllMembers, name, parameterTypes);
    }

    private static DecomposedMember? Find(IReadOnlyList<DecomposedMember> members, string name, IReadOnlyList<string>? parameterTypes)
    {
        return members
            .Where(member => member.PlainName == name)
            .Where(member => parameterTypes is null || (member.MemberInfo?.GetMemberParameters() ?? []).Select(static parameter => parameter.ParameterType.ToString()).SequenceEqual(parameterTypes))
            .OrderBy(static member => member.State is EngineState.Unsupported)
            .ThenBy(static member => member.Depth)
            .ThenBy(static member => member.MemberInfo is FieldInfo)
            .ThenBy(static member => member.MemberInfo?.GetMemberParameters().Length)
            .FirstOrDefault();
    }
}
