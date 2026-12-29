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
///     Determines the stage of an update.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<UpdateStage>))]
public enum UpdateStage
{
    /// <summary>
    ///     A stage of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     RevitLookup searches the published releases.
    /// </summary>
    Checking,

    /// <summary>
    ///     The installed version is the latest one for this version of Revit.
    /// </summary>
    Latest,

    /// <summary>
    ///     A release has a later version.
    /// </summary>
    Available,

    /// <summary>
    ///     RevitLookup downloads the installer.
    /// </summary>
    Downloading,

    /// <summary>
    ///     The installer is downloaded and verified.
    /// </summary>
    Ready,

    /// <summary>
    ///     The installation starts when the last Revit of this version closes.
    /// </summary>
    Waiting,

    /// <summary>
    ///     Windows Installer installs the update.
    /// </summary>
    Installing,

    /// <summary>
    ///     The last step failed.
    /// </summary>
    Failed
}
