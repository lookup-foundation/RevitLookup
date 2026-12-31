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
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Backend.Inspection.Values;

/// <summary>
///     Defines a contract that converts the values of the Revit API.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitValues<in TDocument> where TDocument : class
{
    /// <summary>
    ///     Converts a value of a Revit type that has its own kind in the contract.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The converted value, or <see langword="null" /> if the contract has no kind for the type.</returns>
    InspectedValue? ConvertValue(object value);

    /// <summary>
    ///     Converts the number that a member returned to a unit.
    /// </summary>
    /// <param name="value">The number in the internal unit.</param>
    /// <param name="owner">The object that returned the number.</param>
    /// <param name="member">The member that returned the number.</param>
    /// <param name="document">The document of the object.</param>
    /// <param name="unitSystem">The units of the quantity.</param>
    /// <returns>The converted number, or <see langword="null" /> if Revit doesn't define a specification for the member.</returns>
    QuantityValue? ConvertQuantity(double value, object owner, MemberInfo? member, TDocument? document, UnitSystem unitSystem);

    /// <summary>
    ///     Converts the quantity that describes an object to a unit.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <param name="document">The document of the object, or <see langword="null" /> if the object has none.</param>
    /// <param name="unitSystem">The units of the quantity.</param>
    /// <returns>The converted quantity, or <see langword="null" /> if the descriptor defines none.</returns>
    QuantityValue? ConvertQuantity(Descriptor? descriptor, TDocument? document, UnitSystem unitSystem);

    /// <summary>
    ///     Converts the coordinates of a point to a unit.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="document">The document of the object that returned the value, or <see langword="null" /> if the object has none.</param>
    /// <param name="unitSystem">The units of the coordinates.</param>
    /// <returns>The three coordinates, or <see langword="null" /> if the value isn't a point.</returns>
    IReadOnlyList<QuantityValue>? ConvertCoordinates(object value, TDocument? document, UnitSystem unitSystem);

    /// <summary>
    ///     Converts a number without a specification to the quantities that it can mean.
    /// </summary>
    /// <param name="value">The finite number in an internal unit.</param>
    /// <param name="document">The document of the object that returned the number, or <see langword="null" /> if the object has none.</param>
    /// <param name="unitSystem">The units of the quantities.</param>
    /// <returns>The number as a length, an area, a volume, and an angle.</returns>
    ConvertNumberResult ConvertNumber(double value, TDocument? document, UnitSystem unitSystem);

    /// <summary>
    ///     Checks whether a type represents a color.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true" /> if the type represents a color; otherwise, <see langword="false" />.</returns>
    bool IsColor(Type type);
}
