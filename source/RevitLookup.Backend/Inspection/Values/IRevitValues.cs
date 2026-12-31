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
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Inspection.Values;

/// <summary>
///     Defines a contract that reads the values of the Revit API.
/// </summary>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitValues
{
    /// <summary>
    ///     Converts a value of a Revit type that has its own kind in the contract.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The converted value, or <see langword="null" /> if the contract has no kind for the type.</returns>
    /// <remarks>The method doesn't convert a point and a direction. <see cref="GetCoordinates" /> reads them.</remarks>
    InspectedValue? ConvertValue(object value);

    /// <summary>
    ///     Reads the coordinates of a point or of a direction.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The coordinates in feet and the kind of the vector, or <see langword="null" /> if the value is another object.</returns>
    (double X, double Y, double Z, bool IsDirection)? GetCoordinates(object value);

    /// <summary>
    ///     Finds the specification of the number that a member returned.
    /// </summary>
    /// <param name="owner">The object that returned the number.</param>
    /// <param name="member">The member that returned the number, or <see langword="null" /> for an extension and an item of a collection.</param>
    /// <returns>The specification for <see cref="IRevitUnits{TDocument}" />, or <see langword="null" /> if Revit doesn't define one.</returns>
    object? FindSpecification(object owner, MemberInfo? member);

    /// <summary>
    ///     Reads the quantity that describes an object.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <returns>The number in the internal unit with its specification for <see cref="IRevitUnits{TDocument}" />, or <see langword="null" /> if the descriptor defines none.</returns>
    (double Value, object Specification)? GetQuantity(Descriptor? descriptor);

    /// <summary>
    ///     Checks whether a type represents a color.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true" /> if the type represents a color; otherwise, <see langword="false" />.</returns>
    bool IsColor(Type type);
}
