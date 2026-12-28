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

using System.Diagnostics;
using System.Security.Principal;

namespace RevitLookup.Contracts.Background;

/// <summary>
///     Defines the name of the pipe on which the background process of one Revit version listens.
/// </summary>
public static class BackgroundPipe
{
    /// <summary>
    ///     Creates the name of the pipe for the current user and the current Windows session.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <returns>The name of the pipe.</returns>
    /// <exception cref="ArgumentException"><paramref name="revitVersion" /> is <see langword="null" /> or empty.</exception>
    /// <remarks>On Linux and macOS, the name contains only the version and the user, because each terminal has a separate session.</remarks>
    public static string CreateName(string revitVersion)
    {
        ArgumentException.ThrowIfNullOrEmpty(revitVersion);

        if (!OperatingSystem.IsWindows())
        {
            return $"RevitLookup.{revitVersion}.{Environment.UserName}";
        }

        using var identity = WindowsIdentity.GetCurrent();
        using var process = Process.GetCurrentProcess();

        return $"RevitLookup.{revitVersion}.{identity.User!.Value}.{process.SessionId}";
    }
}
