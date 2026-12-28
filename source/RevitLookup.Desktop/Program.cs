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

using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Pipes;
using StreamJsonRpc;

if (args is not [var pipeName])
{
    await Console.Error.WriteLineAsync("Open RevitLookup from Revit. The add-in passes the name of the pipe as an argument.");
    return 2;
}

try
{
    // The add-in creates the pipe before it starts the window process
    var pipe = await PipeClient.ConnectAsync(pipeName, TimeSpan.FromSeconds(10), CancellationToken.None);

    using var addin = AddinClient.Open(pipe, NullLogger.Instance);
    await addin.InitializeAsync(CancellationToken.None);
    await addin.Completion;

    return 0;
}
catch (Exception exception) when (exception is ConnectionLostException or IOException)
{
    // Revit closed during the handshake
    return 0;
}
catch (Exception exception)
{
    await Console.Error.WriteLineAsync(exception.ToString());
    return 1;
}
