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

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Represents the type whose members an object shows.
/// </summary>
/// <param name="Type">The type.</param>
/// <param name="IsStatic"><see langword="true" /> if the object is the type itself, which shows only its static members; otherwise, <see langword="false" />.</param>
internal readonly record struct ObjectType(Type Type, bool IsStatic)
{
    /// <summary>
    ///     Returns the type of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The runtime type of the object, or the object itself if it is a type.</returns>
    public static ObjectType FromValue(object value)
    {
        return value is Type type ? new ObjectType(type, IsStatic: true) : new ObjectType(value.GetType(), IsStatic: false);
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
}
