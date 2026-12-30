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
using RevitLookup.Cli.Commands;
using RevitLookup.Cli.Sessions;

var consoleEncoding = Console.OutputEncoding;

if (OperatingSystem.IsWindows())
{
    // The default code page of a console has no signs for the names of many models
    Console.OutputEncoding = Encoding.UTF8;
}

try
{
    var progress = Console.IsOutputRedirected || Console.IsErrorRedirected ? TextWriter.Null : Console.Error;

    return await CommandLine.RunAsync(args, new RevitConnector(RevitVersions.Find, TimeProvider.System), Console.Out, Console.Error, progress, CancellationToken.None);
}
finally
{
    if (OperatingSystem.IsWindows())
    {
        Console.OutputEncoding = consoleEncoding;
    }
}
