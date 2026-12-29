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

using System.Collections;
using System.Runtime.CompilerServices;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Represents the type whose members an object shows.
/// </summary>
/// <param name="Type">The type.</param>
/// <param name="IsStatic"><see langword="true" /> if the object is the type itself, which shows only its static members; otherwise, <see langword="false" />.</param>
internal readonly record struct ObjectType(Type Type, bool IsStatic)
{
    /// <summary>
    ///     Gets the type that a person sees.
    /// </summary>
    /// <value>The result of <see cref="GetVisibleType" />.</value>
    public Type VisibleType { get; private init; } = Type;

    /// <summary>
    ///     Gets the name of <see cref="VisibleType" /> without the namespaces.
    /// </summary>
    public string Name => TypeName.Shorten(VisibleType.ToString());

    /// <summary>
    ///     Returns the type of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="declaredType">The type of the member that returned the object, or <see langword="null" /> if it is unknown.</param>
    /// <returns>The runtime type of the object, or the object itself if it is a type.</returns>
    public static ObjectType FromValue(object value, Type? declaredType = null)
    {
        return value is Type type ? new ObjectType(type, IsStatic: true) : new ObjectType(value.GetType(), IsStatic: false) { VisibleType = GetVisibleType(value.GetType(), declaredType) };
    }

    /// <summary>
    ///     Returns the name of an object.
    /// </summary>
    /// <param name="name">The name from the descriptor of the object.</param>
    /// <param name="typeName">The name of <see cref="Type" />, which is also the name of an object without another one.</param>
    /// <returns>The name of the object, or <see cref="Name" /> for an object without a name.</returns>
    public string GetObjectName(string name, string typeName)
    {
        return VisibleType != Type && name == typeName ? Name : name;
    }

    /// <summary>
    ///     Returns the type whose name a person sees as the declaring type of a member.
    /// </summary>
    /// <param name="declaringType">The type that declares the member.</param>
    /// <returns><see cref="VisibleType" /> if <paramref name="declaringType" /> is <see cref="Type" /> and implements it; otherwise, <paramref name="declaringType" />.</returns>
    public Type GetVisibleDeclaringType(Type declaringType)
    {
        return declaringType == Type && VisibleType.IsAssignableFrom(declaringType) ? VisibleType : declaringType;
    }

    /// <summary>
    ///     Returns the type and its base types.
    /// </summary>
    /// <returns>The types from the most derived one, without <see cref="object" />.</returns>
    public IEnumerable<Type> GetHierarchy()
    {
        for (var type = Type; type?.BaseType is not null; type = type.BaseType)
        {
            yield return type;
        }
    }

    /// <summary>
    ///     Returns the type that a person sees in place of a runtime type.
    /// </summary>
    /// <param name="type">The runtime type.</param>
    /// <param name="declaredType">The type of the member that returned the object, or <see langword="null" /> if it is unknown.</param>
    /// <returns>
    ///     The type of the variants for a set of them.
    ///     The declared type or the public interface for a type that the compiler generated.
    ///     The runtime type for any other object, and for a generated type without an interface.
    /// </returns>
    public static Type GetVisibleType(Type type, Type? declaredType = null)
    {
        if (typeof(IVariant).IsAssignableFrom(type) && type.GetGenericArguments() is [var variantType])
        {
            return variantType;
        }

        // The designer also marks classes as generated, but their names are valid in C#
        if (type.Name[0] is not '<' || !type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
        {
            return type;
        }

        return declaredType is not null && declaredType != typeof(object) ? declaredType : FindInterface(type) ?? type;
    }

    /// <summary>
    ///     Finds the public interface with the most members, for example <see cref="IList{T}" /> of a list.
    /// </summary>
    /// <remarks>An iterator is a collection and its enumerator in one class.</remarks>
    private static Type? FindInterface(Type type)
    {
        return type.GetInterfaces()
            .Where(static implementedType => implementedType.IsVisible)
            .OrderByDescending(typeof(IEnumerable).IsAssignableFrom)
            .ThenByDescending(static implementedType => implementedType.GetInterfaces().Length)
            .ThenBy(static implementedType => implementedType.ToString(), StringComparer.Ordinal)
            .FirstOrDefault();
    }
}
