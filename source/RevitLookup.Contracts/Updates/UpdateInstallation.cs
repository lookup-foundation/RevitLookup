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

using RevitLookup.Contracts.Background;

namespace RevitLookup.Contracts.Updates;

/// <summary>
///     Defines the mutex that exists during the installation of an update.
/// </summary>
/// <remarks>During the installation, an add-in doesn't start the background process, because Windows Installer replaces its files.</remarks>
internal static class UpdateInstallation
{
    /// <summary>
    ///     Determines whether an update of RevitLookup for one version of Revit installs.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <returns><see langword="true" /> if the installation runs; otherwise, <see langword="false" />.</returns>
    public static bool IsRunning(string revitVersion)
    {
        return BackgroundInstance.Exists(CreateName(revitVersion));
    }

    /// <summary>
    ///     Reserves the installation for this process.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <returns>The reservation, or <see langword="null" /> if another process installs an update for this version.</returns>
    /// <remarks>The thread that calls the method owns the reservation.</remarks>
    public static BackgroundInstance? TryBegin(string revitVersion)
    {
        return BackgroundInstance.Acquire(CreateName(revitVersion), TimeSpan.Zero);
    }

    // An administrator who confirms the installation can be another user, therefore the name contains no user
    private static string CreateName(string revitVersion)
    {
        return $"RevitLookup.{revitVersion}.Update";
    }
}
