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
using RevitLookup.Contracts.Inspection.Values;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Defines a contract that finds the parameters of the objects, reads their values, and changes them.
/// </summary>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitParameters
{
    /// <summary>
    ///     Returns the parameters of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The parameters in the order of the Properties palette and then the ones that the palette doesn't show.</returns>
    /// <remarks>An element and a collection of the parameters of one element have parameters. The list of another object is empty.</remarks>
    IReadOnlyList<object> GetParameters(object value);

    /// <summary>
    ///     Finds a parameter of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="key">The name of the <c>BuiltInParameter</c>, the GUID, or the name of the parameter.</param>
    /// <returns>The parameter, or <see langword="null" /> if the object has no such parameter.</returns>
    object? FindParameter(object value, string key);

    /// <summary>
    ///     Describes the declaration of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="owner">The object that <see cref="GetParameters" /> or <see cref="FindParameter" /> received.</param>
    /// <returns>The pending member without its value.</returns>
    InspectedMember DescribeParameter(object parameter, object owner);

    /// <summary>
    ///     Reads the value of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="unitSystem">The units of a quantity.</param>
    /// <returns>The value as an <see cref="InspectedValue" />, or the text, the number, or the ID that Revit stores.</returns>
    object ReadParameter(object parameter, UnitSystem unitSystem);

    /// <summary>
    ///     Assigns a new value to a parameter in the open transaction.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="text">The text of the value in the units of the project.</param>
    /// <param name="reason">When this method returns, contains the message of Revit if the parameter doesn't accept the text and Revit states the reason.</param>
    /// <returns><see langword="true" /> if the parameter has the new value; otherwise, <see langword="false" />.</returns>
    bool TryWriteParameter(object parameter, string text, out string? reason);
}
