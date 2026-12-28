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

namespace Installer.Msi.Tests;

/// <summary>
///     Provides the programs that the tests start under the names of Revit and RevitLookup.
/// </summary>
/// <remarks>Each program is a copy of <c>cmd.exe</c>, which runs until its standard input closes.</remarks>
internal static class TestPrograms
{
    /// <summary>
    ///     Copies the program to the specified path.
    /// </summary>
    public static void Copy(string path)
    {
        File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), path, overwrite: true);
    }

    /// <summary>
    ///     Starts the program at the specified path.
    /// </summary>
    /// <returns>The running process. The caller ends and disposes it.</returns>
    public static Process Start(string path)
    {
        return Process.Start(new ProcessStartInfo(path)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true
        })!;
    }
}
