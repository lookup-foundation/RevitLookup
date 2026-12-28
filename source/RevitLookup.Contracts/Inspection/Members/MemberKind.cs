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

namespace RevitLookup.Contracts.Inspection.Members;

/// <summary>
///     Determines the kind of a member.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<MemberKind>))]
public enum MemberKind
{
    /// <summary>
    ///     A kind of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     A property of the class.
    /// </summary>
    Property,

    /// <summary>
    ///     A method of the class.
    /// </summary>
    Method,

    /// <summary>
    ///     A field of the class.
    /// </summary>
    Field,

    /// <summary>
    ///     An event of the class.
    /// </summary>
    Event,

    /// <summary>
    ///     A member that a descriptor adds.
    /// </summary>
    Extension,

    /// <summary>
    ///     A parameter of an element.
    /// </summary>
    Parameter
}
