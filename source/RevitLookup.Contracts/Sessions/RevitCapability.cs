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

namespace RevitLookup.Contracts.Sessions;

/// <summary>
///     Determines a function that only some versions of Revit support.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<RevitCapability>))]
public enum RevitCapability
{
    /// <summary>
    ///     A capability of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     The selection, the picks, the shapes in the views, and the commands of Revit.
    /// </summary>
    UserInterface,

    /// <summary>
    ///     The light and the dark theme of Revit.
    /// </summary>
    Theme,

    /// <summary>
    ///     The selection of a curve, an edge, a face, and a solid.
    /// </summary>
    GeometrySelection,

    /// <summary>
    ///     The run of a C# script.
    /// </summary>
    Scripts
}
