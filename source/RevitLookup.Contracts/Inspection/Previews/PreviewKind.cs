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

namespace RevitLookup.Contracts.Inspection.Previews;

/// <summary>
///     Determines the drawing in the details of an object.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<PreviewKind>))]
public enum PreviewKind
{
    /// <summary>
    ///     A drawing of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     The layers of a wall, a floor, a roof, or a ceiling.
    /// </summary>
    CompoundStructure,

    /// <summary>
    ///     The boundary of a room.
    /// </summary>
    RoomBoundary,

    /// <summary>
    ///     The geometry that Revit can draw in its views.
    /// </summary>
    Shape,

    /// <summary>
    ///     The outline of a sheet and the views on it.
    /// </summary>
    Sheet,

    /// <summary>
    ///     The color of a material.
    /// </summary>
    Color,

    /// <summary>
    ///     The pixels of an image.
    /// </summary>
    Image
}
