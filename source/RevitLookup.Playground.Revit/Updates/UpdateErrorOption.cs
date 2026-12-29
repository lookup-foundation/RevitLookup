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

namespace RevitLookup.Playground.Revit.Updates;

/// <summary>
///     Determines which step of the update fails.
/// </summary>
internal enum UpdateErrorOption
{
    /// <summary>
    ///     Every step succeeds.
    /// </summary>
    None,

    /// <summary>
    ///     A check and a download fail without a response of the server.
    /// </summary>
    Connection,

    /// <summary>
    ///     The content of the downloaded file differs from the release.
    /// </summary>
    DamagedFile,

    /// <summary>
    ///     The certificate of the downloaded file names another publisher.
    /// </summary>
    OtherPublisher,

    /// <summary>
    ///     A person declines the administrator rights that Windows Installer requests.
    /// </summary>
    AdministratorRights,

    /// <summary>
    ///     Windows Installer returns the error 1603.
    /// </summary>
    Installation
}
