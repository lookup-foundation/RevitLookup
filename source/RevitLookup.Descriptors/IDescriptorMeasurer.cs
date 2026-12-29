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

namespace RevitLookup.Descriptors;

/// <summary>
///     Defines a contract that describes an object by a quantity, for example a face by its area.
/// </summary>
/// <remarks>The name of the descriptor doesn't contain the quantity, because the units of the document determine its text.</remarks>
[PublicAPI]
public interface IDescriptorMeasurer
{
    /// <summary>
    ///     Gets the quantity of the object.
    /// </summary>
    /// <value>
    ///     The number in the internal units of Revit and its specification, for example <see cref="SpecTypeId.Area" />.
    ///     <see langword="null" /> if the object has no quantity, for example an unbound line.
    /// </value>
    (double InternalValue, ForgeTypeId SpecTypeId)? Quantity { get; }
}
