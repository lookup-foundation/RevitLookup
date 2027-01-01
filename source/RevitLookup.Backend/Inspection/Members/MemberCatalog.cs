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

using System.Collections.Concurrent;
using System.Reflection;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Enums;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection.Members;
using EngineState = LookupEngine.Abstractions.Enums.MemberState;
using MemberFilter = RevitLookup.Contracts.Inspection.Members.MemberFilter;
using MemberState = RevitLookup.Contracts.Inspection.Members.MemberState;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Represents the declared members of the types that a client opened.
/// </summary>
/// <param name="getArgumentKind">The function that returns the kind of the text for the type of a parameter.</param>
/// <remarks>Any thread can call the methods.</remarks>
internal sealed class MemberCatalog(Func<Type, ArgumentKind> getArgumentKind)
{
    private static readonly string[] BooleanOptions = [ValueText.Format(true), ValueText.Format(false)];
    private static readonly string RootTypeName = typeof(object).ToString();

    private readonly ConcurrentDictionary<MemberInfo, InspectedMember> _declarations = new();
    private readonly ConcurrentDictionary<ObjectType, IReadOnlyList<InspectedMember>> _declaredMembers = new();
    private readonly ConcurrentDictionary<ObjectType, IReadOnlyList<InspectedMember>> _members = new();

    /// <summary>
    ///     Gets the filter that selects every member.
    /// </summary>
    public static MemberFilter CompleteFilter { get; } = new()
    {
        IncludeFields = true,
        IncludePrivateMembers = true,
        IncludeRootMembers = true,
        IncludeStaticMembers = true,
        IncludeUnsupported = true
    };

    /// <summary>
    ///     Creates a catalog without types.
    /// </summary>
    /// <returns>The catalog, which finds the kinds of the arguments with the same function.</returns>
    public MemberCatalog CreateEmpty()
    {
        return new MemberCatalog(getArgumentKind);
    }

    /// <summary>
    ///     Checks whether the catalog contains the members that the descriptors of a type define.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true" /> if <see cref="Add" /> was called for the type; otherwise, <see langword="false" />.</returns>
    public bool Contains(ObjectType type)
    {
        return _members.ContainsKey(type);
    }

    /// <summary>
    ///     Adds the members of a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="members">Every member of an object of the type.</param>
    public void Add(ObjectType type, IEnumerable<DecomposedMember> members)
    {
        _members[type] = members
            .Select(member => Describe(member, type) with { State = GetDeclaredState(member) })
            .ToArray();
    }

    /// <summary>
    ///     Returns the members of a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="filter">The filter of the members.</param>
    /// <returns>The members without their values.</returns>
    /// <remarks>If the catalog doesn't contain the type, the result has no extensions, and no member is disabled.</remarks>
    public IReadOnlyList<InspectedMember> GetMembers(ObjectType type, MemberFilter filter)
    {
        return GetMembers(type).Where(IsSelected).ToArray();

        bool IsSelected(InspectedMember member)
        {
            return (filter.IncludeFields || member.Kind is not MemberKind.Field)
                   && (filter.IncludePrivateMembers || member.Attributes?.Contains(MemberAttribute.Private) is not true)
                   && (filter.IncludeRootMembers || member.DeclaringType != RootTypeName)
                   && (filter.IncludeStaticMembers || type.IsStatic || member.Attributes?.Contains(MemberAttribute.Static) is not true)
                   && (filter.IncludeUnsupported || member.State is not (MemberState.Disabled or MemberState.ArgumentsRequired));
        }
    }

    /// <summary>
    ///     Finds a member of a type by its name.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The name of the member.</param>
    /// <returns>The member of the most derived type, or <see langword="null" /> if the type has no member with the name.</returns>
    public InspectedMember? FindMember(ObjectType type, string name)
    {
        return GetMembers(type).LastOrDefault(member => member.Name == name);
    }

    /// <summary>
    ///     Returns the state of a member that wasn't evaluated.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The state before the first call of the member.</returns>
    public static MemberState GetDeclaredState(DecomposedMember member)
    {
        return member.State switch
        {
            _ when member.IsUnsupported => member.State is EngineState.Disabled ? MemberState.Disabled : MemberState.ArgumentsRequired,
            EngineState.Deferred => MemberState.Deferred,
            _ => MemberState.Pending
        };
    }

    /// <summary>
    ///     Describes the declaration of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="type">The type of the object.</param>
    /// <returns>The pending member without its value.</returns>
    public InspectedMember Describe(DecomposedMember member, ObjectType type)
    {
        if (member.MemberInfo is { } declaration)
        {
            return Describe(declaration, type);
        }

        return new InspectedMember
        {
            Kind = MemberKind.Extension,
            Name = member.Name,
            DeclaringType = type.GetVisibleDeclaringType(GetDeclaringType(member, type) ?? typeof(object)).ToString(),
            ReturnType = (member.Value.RawValue?.GetType() is { } returnType ? ObjectType.GetVisibleType(returnType) : typeof(object)).ToString(),
            Attributes = GetAttributes((member.MemberAttributes & MemberAttributes.Static) != 0, isPrivate: false),
            CanWrite = false,
            State = MemberState.Pending
        };
    }

    private InspectedMember Describe(MemberInfo member, ObjectType type)
    {
        var declaration = _declarations.GetOrAdd(member, CreateDeclaration);

        return type.VisibleType == type.Type ? declaration : declaration with { DeclaringType = type.GetVisibleDeclaringType(member.DeclaringType!).ToString() };
    }

    private IReadOnlyList<InspectedMember> GetMembers(ObjectType type)
    {
        return _members.TryGetValue(type, out var members) ? members : _declaredMembers.GetOrAdd(type, GetDeclaredMembers);
    }

    private IReadOnlyList<InspectedMember> GetDeclaredMembers(ObjectType type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var typeFlags = type.IsStatic ? flags : flags | BindingFlags.Instance;

        return type.GetHierarchy()
            .Append(typeof(object))
            .Reverse()
            .SelectMany(declaringType => declaringType.GetMembers(typeFlags))
            .Where(member => member switch
            {
                PropertyInfo property => !property.IsSpecialName,
                MethodInfo method => method is { IsSpecialName: false } and not { IsFamily: true, IsSecurityCritical: true },
                FieldInfo field => !field.IsSpecialName,
                EventInfo => !type.IsStatic,
                _ => false
            })
            .Select(member => Describe(member, type) with { State = GetDeclaredState(member) })
            .ToArray();
    }

    private static MemberState GetDeclaredState(MemberInfo member)
    {
        if (member.GetMemberParameters().Length > 0 || member is PropertyInfo { CanRead: false } or MethodInfo { IsGenericMethodDefinition: true })
        {
            return MemberState.ArgumentsRequired;
        }

        return member is MethodInfo method && !method.IsRead(method.DeclaringType!) ? MemberState.Deferred : MemberState.Pending;
    }

    private static Type? GetDeclaringType(DecomposedMember member, ObjectType type)
    {
        var hierarchy = type.GetHierarchy().ToList();

        return hierarchy.ElementAtOrDefault(member.Depth + hierarchy.Count);
    }

    private InspectedMember CreateDeclaration(MemberInfo member)
    {
        var valueType = member.GetValueType();
        var parameters = member.GetMemberParameters();
        var accessor = member switch
        {
            PropertyInfo property => property.GetMethod ?? property.SetMethod,
            EventInfo eventInfo => eventInfo.AddMethod,
            _ => member as MethodBase
        };

        var isStatic = accessor?.IsStatic ?? member is FieldInfo { IsStatic: true };
        var isPublic = accessor?.IsPublic ?? member is FieldInfo { IsPublic: true };
        var canWrite = member is PropertyInfo { SetMethod.IsPublic: true } or FieldInfo { IsInitOnly: false, IsLiteral: false, IsPublic: true } && parameters.Length == 0;

        return new InspectedMember
        {
            Kind = member switch
            {
                PropertyInfo => MemberKind.Property,
                FieldInfo => MemberKind.Field,
                EventInfo => MemberKind.Event,
                _ => MemberKind.Method
            },
            Name = member.Name,
            DeclaringType = member.DeclaringType!.ToString(),
            ReturnType = valueType.ToString(),
            Attributes = GetAttributes(isStatic, !isPublic),
            CanWrite = canWrite,
            TypeParameters = member is MethodInfo { IsGenericMethodDefinition: true } method ? Array.ConvertAll(method.GetGenericArguments(), static type => type.Name) : null,
            Parameters = parameters.Length == 0 ? null : Array.ConvertAll(parameters, CreateParameter),
            Options = canWrite && valueType.IsEnum ? Enum.GetNames(valueType) : null,
            State = MemberState.Pending
        };
    }

    private MemberParameter CreateParameter(ParameterInfo parameter)
    {
        var type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
        var itemType = ArgumentCollection.FindItemType(type);
        var kind = parameter.Member is MethodInfo { IsGenericMethodDefinition: true } ? ArgumentKind.Unsupported : getArgumentKind(type);
        IReadOnlyList<string>? options = kind switch
        {
            ArgumentKind.Boolean => BooleanOptions,
            ArgumentKind.Enum => Enum.GetNames(itemType ?? type),
            _ => null
        };

        return new MemberParameter
        {
            Kind = kind,
            IsCollection = kind is not ArgumentKind.Unsupported && itemType is not null,
            Name = parameter.Name ?? string.Empty,
            Type = parameter.ParameterType.ToString(),
            DefaultValue = parameter.HasDefaultValue ? ValueText.Format(parameter.DefaultValue) : null,
            Options = options is not null && type != parameter.ParameterType ? [..options, ValueText.Null] : options
        };
    }

    private static IReadOnlyList<MemberAttribute>? GetAttributes(bool isStatic, bool isPrivate)
    {
        return (isStatic, isPrivate) switch
        {
            (true, true) => [MemberAttribute.Static, MemberAttribute.Private],
            (true, false) => [MemberAttribute.Static],
            (false, true) => [MemberAttribute.Private],
            _ => null
        };
    }
}
