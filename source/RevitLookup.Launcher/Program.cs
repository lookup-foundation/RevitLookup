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

using System.Text;
using RevitLookup.Launcher.Programs;
using RevitLookup.Launcher.Versions;

var versions = InstalledVersions.Read();
if (versions.Count == 0)
{
    WriteError("RevitLookup is not installed. Install it for your version of Revit: https://github.com/lookup-foundation/RevitLookup/releases");
}

foreach (var version in versions)
{
    try
    {
        return ProgramRunner.Run(version, args);
    }
    catch (ProgramException exception)
    {
        WriteError(exception.Message);
    }
}

return 1;

static void WriteError(string text)
{
    if (!OperatingSystem.IsWindows())
    {
        Console.Error.WriteLine(text);
        return;
    }

    // The next program inherits the encoding of the console
    var encoding = Console.OutputEncoding;
    Console.OutputEncoding = Encoding.UTF8;

    try
    {
        Console.Error.WriteLine(text);
    }
    finally
    {
        Console.OutputEncoding = encoding;
    }
}
