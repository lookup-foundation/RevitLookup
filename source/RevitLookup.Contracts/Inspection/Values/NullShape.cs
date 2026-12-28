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

namespace RevitLookup.Contracts.Inspection.Values;

/// <summary>
///     Determines what a member returns in place of <see langword="null" />.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<NullShape>))]
public enum NullShape
{
    /// <summary>
    ///     A shape of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     An object of a class.
    /// </summary>
    Object,

    /// <summary>
    ///     A text.
    /// </summary>
    Text,

    /// <summary>
    ///     A color.
    /// </summary>
    Color
}
