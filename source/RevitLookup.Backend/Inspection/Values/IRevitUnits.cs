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

using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Backend.Inspection.Values;

/// <summary>
///     Defines a contract that returns the units of Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
public interface IRevitUnits<in TDocument> where TDocument : class
{
    /// <summary>
    ///     Returns the specification of a kind of number.
    /// </summary>
    /// <param name="kind">The kind of the number.</param>
    /// <returns>The specification that <see cref="GetFormat" /> accepts.</returns>
    object GetSpecification(QuantityKind kind);

    /// <summary>
    ///     Returns the unit of a specification.
    /// </summary>
    /// <param name="specification">The specification.</param>
    /// <param name="document">The document of the object, or <see langword="null" /> if the object has none.</param>
    /// <param name="quantityUnitSystem">The unit system that the client requests.</param>
    /// <returns>The unit of the document, or the default metric or imperial unit of Revit.</returns>
    /// <remarks>For an object without a document, the active document determines the units. If no document is open, the units are metric.</remarks>
    QuantityFormat GetFormat(object specification, TDocument? document, QuantityUnitSystem quantityUnitSystem);
}
