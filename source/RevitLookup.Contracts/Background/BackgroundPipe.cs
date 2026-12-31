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
    private const string ProductName = "RevitLookup";

    /// <summary>
    ///     Creates the name of the pipe for the current user, the current Windows session, and a product folder.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <param name="productFolderName">The name of the folder with the settings and the logs.</param>
    /// <returns>The name of the pipe.</returns>
    /// <exception cref="ArgumentException"><paramref name="revitVersion" /> is <see langword="null" /> or empty.</exception>
    /// <remarks>
    ///     The name contains <paramref name="productFolderName" /> only if it differs from <c>RevitLookup</c>, the folder of an installed RevitLookup.
    ///     On Linux and macOS, the name doesn't contain the session, because each terminal has a separate one.
    /// </remarks>
    public static string CreateName(string revitVersion, string productFolderName)
    {
        ArgumentException.ThrowIfNullOrEmpty(revitVersion);

        var name = $"{ProductName}.{revitVersion}.{GetSessionName()}";

        return productFolderName == ProductName ? name : $"{name}.{productFolderName}";
    }

    private static string GetSessionName()
    {
        if (!OperatingSystem.IsWindows())
        {
            return Environment.UserName;
        }

        using var identity = WindowsIdentity.GetCurrent();
        using var process = Process.GetCurrentProcess();

        return $"{identity.User!.Value}.{process.SessionId}";
    }
}
