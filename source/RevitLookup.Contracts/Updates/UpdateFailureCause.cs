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

namespace RevitLookup.Contracts.Updates;

/// <summary>
///     Determines why a step of the update failed.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<UpdateFailureCause>))]
public enum UpdateFailureCause
{
    /// <summary>
    ///     A cause of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     The connection to GitHub failed or timed out.
    /// </summary>
    Connection,

    /// <summary>
    ///     GitHub returned an error or an unexpected response.
    /// </summary>
    Server,

    /// <summary>
    ///     GitHub received too many requests from this network.
    /// </summary>
    RequestLimit,

    /// <summary>
    ///     The operating system rejected the write of a file.
    /// </summary>
    Storage,

    /// <summary>
    ///     The size or the checksum of the installer differs from the published one.
    /// </summary>
    DamagedFile,

    /// <summary>
    ///     The installer has no valid signature of the publisher of RevitLookup.
    /// </summary>
    Signature,

    /// <summary>
    ///     A person declined the administrator rights.
    /// </summary>
    AdministratorRights,

    /// <summary>
    ///     The installer failed.
    /// </summary>
    Installer,

    /// <summary>
    ///     The background process of RevitLookup returned no response.
    /// </summary>
    BackgroundProcess
}
