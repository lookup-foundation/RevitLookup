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

using System.Text.Json.Serialization;
using RevitLookup.Contracts.Serialization;

namespace RevitLookup.Contracts.Inspection;

/// <summary>
///     Determines the unit system of the quantities in a response.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<QuantityUnitSystem>))]
public enum QuantityUnitSystem
{
    /// <summary>
    ///     A unit system of a later minor version of the protocol. The response contains the units of the project.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     The units of the document that contains the object.
    /// </summary>
    /// <remarks>If the object has no document, the active document determines the units.</remarks>
    Project,

    /// <summary>
    ///     The default metric units of Revit.
    /// </summary>
    Metric,

    /// <summary>
    ///     The default imperial units of Revit.
    /// </summary>
    Imperial
}
