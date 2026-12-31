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

using LookupEngine;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Options;
using RevitLookup.Backend.Inspection.Members;
using MemberFilter = RevitLookup.Contracts.Inspection.Members.MemberFilter;

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Reads the names, the members, and the items of objects.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="descriptors">The descriptors of the types.</param>
/// <param name="wait">The function that blocks the thread before the reading of a member with the specified name and returns the time of the wait, or <see langword="null" /> for no wait.</param>
/// <remarks>Only <see cref="Evaluate" /> evaluates a member.</remarks>
internal sealed class ObjectComposer<TDocument>(DescriptorMap descriptors, Func<string, TimeSpan>? wait = null) where TDocument : class
{
    private readonly MethodEvaluationPolicy _evaluationPolicy = new() { EvaluatedFilter = static (method, declaringType) => method.IsRead(declaringType) };

    /// <summary>
    ///     Reads the name and the type of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="document">The document that the descriptors receive.</param>
    /// <returns>The object, or the object that its descriptor returns in place of it.</returns>
    public DecomposedObject ReadObject(object value, TDocument? document)
    {
        return document is null
            ? LookupComposer.DecomposeObject(value, Configure(new DecomposeOptions()))
            : LookupComposer.DecomposeObject(value, Configure(new DecomposeOptions<TDocument> { Context = document }));
    }

    /// <summary>
    ///     Reads the name and the type of a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="document">The document that the descriptors receive.</param>
    /// <returns>The value, or the object that its descriptor returns in place of it.</returns>
    public DecomposedValue ReadValue(object? value, TDocument? document)
    {
        return CreateValue(value is null ? LookupComposer.DecomposeObject(value) : ReadObject(value, document));
    }

    /// <summary>
    ///     Creates the value of a member that returns an object.
    /// </summary>
    /// <param name="decomposedObject">The object.</param>
    /// <returns>The value.</returns>
    public static DecomposedValue CreateValue(DecomposedObject decomposedObject)
    {
        return new DecomposedValue
        {
            RawValue = decomposedObject.RawValue,
            Name = decomposedObject.Name,
            TypeName = decomposedObject.TypeName,
            TypeFullName = decomposedObject.TypeFullName,
            Description = decomposedObject.Description,
            Descriptor = decomposedObject.Descriptor
        };
    }

    /// <summary>
    ///     Lists the members of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="document">The document that the descriptors receive.</param>
    /// <param name="filter">The filter of the members.</param>
    /// <returns>The members without their values.</returns>
    /// <remarks>Each list starts with the members of <see cref="object" />, because the depth of a member is relative to the first type.</remarks>
    public List<DecomposedMember> ListMembers(object value, TDocument? document, MemberFilter filter)
    {
        return document is null
            ? LookupComposer.DecomposeMembers(value, Configure(new DecomposeOptions(), filter))
            : LookupComposer.DecomposeMembers(value, Configure(new DecomposeOptions<TDocument> { Context = document }, filter));
    }

    /// <summary>
    ///     Evaluates a member of <see cref="ListMembers" />.
    /// </summary>
    /// <param name="member">The member, which receives its value and its time.</param>
    public void Evaluate(DecomposedMember member)
    {
        var waitTime = Wait(member.PlainName);
        member.Evaluate();
        member.ComputationTime += waitTime.TotalMilliseconds;
    }

    /// <summary>
    ///     Waits before the reading of a parameter or before a call with arguments.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The time of the wait.</returns>
    public TimeSpan Wait(string memberName)
    {
        return wait?.Invoke(memberName) ?? TimeSpan.Zero;
    }

    /// <summary>
    ///     Reads one item of a collection.
    /// </summary>
    /// <param name="value">The collection.</param>
    /// <param name="document">The document that the descriptors receive.</param>
    /// <param name="step">The step of the path with the index or the key of the item.</param>
    /// <returns>The item, or a failed member if the collection doesn't contain it.</returns>
    public DecomposedMember ReadItem(object value, TDocument? document, MemberPath step)
    {
        // The search for a key ends after this number of items, and Revit has more than 500 commands
        const int maxItems = int.MaxValue;

        return document is null
            ? LookupComposer.DecomposeMembers(value, [step], Configure(new DecomposeOptions { MaxItems = maxItems }))[0]
            : LookupComposer.DecomposeMembers(value, [step], Configure(new DecomposeOptions<TDocument> { Context = document, MaxItems = maxItems }))[0];
    }

    private TOptions Configure<TOptions>(TOptions options) where TOptions : DecomposeOptions
    {
        options.Descriptors = descriptors;
        options.EnableRedirection = true;
        options.IncludeRoot = true;

        return options;
    }

    private TOptions Configure<TOptions>(TOptions options, MemberFilter filter) where TOptions : DecomposeOptions
    {
        Configure(options);

        options.DeferEvaluation = true;
        options.EvaluationPolicy = _evaluationPolicy;
        options.EnableExtensions = true;
        options.MaxItems = 0;
        options.IncludeEvents = true;
        options.IncludeFields = filter.IncludeFields;
        options.IncludePrivateMembers = filter.IncludePrivateMembers;
        options.IncludeStaticMembers = filter.IncludeStaticMembers;
        options.IncludeUnsupported = filter.IncludeUnsupported;

        return options;
    }
}
