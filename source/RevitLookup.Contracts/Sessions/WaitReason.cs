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
///     Determines what blocks the queue of the Revit thread.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<WaitReason>))]
public enum WaitReason
{
    /// <summary>
    ///     A reason of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     A dialog of Revit is open.
    /// </summary>
    DialogOpen,

    /// <summary>
    ///     A command of Revit is active.
    /// </summary>
    CommandActive,

    /// <summary>
    ///     A script of a client is active.
    /// </summary>
    ScriptActive
}
