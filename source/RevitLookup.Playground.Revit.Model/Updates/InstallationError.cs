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

namespace RevitLookup.Playground.Revit.Model.Updates;

/// <summary>
///     Determines how the installation of a downloaded update fails.
/// </summary>
internal enum InstallationError
{
    /// <summary>
    ///     Every installation succeeds.
    /// </summary>
    None,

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
    WindowsInstaller
}
