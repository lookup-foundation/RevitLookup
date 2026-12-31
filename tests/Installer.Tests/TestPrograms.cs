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
using WixSharp;
using File = System.IO.File;

namespace Installer.Tests;

internal static class TestPrograms
{
    // Windows Installer compares the versions of the files: .NET 11 is above Windows 10, and Windows 10 is above WixSharp 2
    public static string NewestFile => typeof(Enumerable).Assembly.Location;

    public static string NewerFile => Path.Combine(Environment.SystemDirectory, "cmd.exe");

    public static string OlderFile => typeof(Project).Assembly.Location;

    public static void Copy(string path)
    {
        File.Copy(NewerFile, path, overwrite: true);
    }

    public static Process Start(string path)
    {
        // The program is cmd.exe, which runs until its standard input closes
        return Process.Start(new ProcessStartInfo(path)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true
        })!;
    }
}
