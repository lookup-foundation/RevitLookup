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

namespace RevitLookup.Contracts.Updates.Installation;

/// <summary>
///     Represents the result that the updater writes after the installation.
/// </summary>
internal sealed record InstallationResult
{
    /// <summary>
    ///     Gets or initializes the exit code of Windows Installer, or <see langword="null" /> if it didn't start.
    /// </summary>
    public int? ExitCode { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether Windows Installer received no administrator rights.
    /// </summary>
    public bool IsDeclined { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the installation must start again after the next Revit closes.
    /// </summary>
    /// <remarks>
    ///     An open Revit, another installation, or a required restart of Windows postpones the installation.
    ///     The background process of the new version ignores the value: Windows Installer also requires a restart to delete the previous file of a running launcher.
    /// </remarks>
    public bool IsPostponed { get; init; }
}
