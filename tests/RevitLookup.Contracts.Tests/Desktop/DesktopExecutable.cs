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

using System.Reflection;
using Sourcy.DotNet;

namespace RevitLookup.Contracts.Tests.Desktop;

/// <summary>
///     Represents the executable of the window.
/// </summary>
internal static class DesktopExecutable
{
    /// <summary>
    ///     Gets the path of the executable in the configuration of the tests.
    /// </summary>
    public static string Path { get; } = Find();

    private static string Find()
    {
        var configuration = typeof(DesktopExecutable).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        var fileName = OperatingSystem.IsWindows() ? "RevitLookup.Desktop.exe" : "RevitLookup.Desktop";

        return System.IO.Path.Combine(Projects.RevitLookup_Desktop.DirectoryName!, "bin", configuration, "net11.0", fileName);
    }
}
