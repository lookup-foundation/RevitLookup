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
///     Determines whether a member has a value and what the value requires.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<MemberState>))]
public enum MemberState
{
    /// <summary>
    ///     A state of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     The value isn't read yet.
    /// </summary>
    Pending,

    /// <summary>
    ///     The value is read.
    /// </summary>
    Evaluated,

    /// <summary>
    ///     Revit rejected the call without a transaction, or the descriptor defers the member.
    /// </summary>
    Deferred,

    /// <summary>
    ///     The method requires arguments or type arguments.
    /// </summary>
    ArgumentsRequired,

    /// <summary>
    ///     The descriptor disables the member.
    /// </summary>
    Disabled,

    /// <summary>
    ///     The member threw an exception.
    /// </summary>
    Failed
}
