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

using Avalonia;
using Avalonia.Controls;
using RevitLookup.Contracts.Pipes;
using StreamJsonRpc;

namespace RevitLookup.Desktop;

/// <summary>
///     Contains the entry point of the window process.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Connects to the add-in and shows the windows that it requests.
    /// </summary>
    /// <param name="args">The arguments of the command line, which contain the name of the pipe.</param>
    /// <returns>0 if Revit closed the connection, 1 if the connection or the window failed, or 2 if the arguments don't contain the name of the pipe.</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is not [var pipeName])
        {
            Console.Error.WriteLine("Open RevitLookup from Revit. The add-in passes the name of the pipe as an argument.");
            return 2;
        }

        try
        {
            // The add-in creates the pipe before it starts the window process
            DesktopHost.Start(async cancellationToken => await PipeClient.ConnectAsync(pipeName, TimeSpan.FromSeconds(10), cancellationToken));

            return BuildAvaloniaApp().StartWithClassicDesktopLifetime([], ShutdownMode.OnExplicitShutdown);
        }
        catch (Exception exception) when (exception is ConnectionLostException or IOException)
        {
            // Revit closed during the handshake
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            DesktopHost.Stop();
        }
    }

    /// <summary>
    ///     Creates the builder of the application.
    /// </summary>
    /// <returns>The <see cref="AppBuilder" />.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
    }
}
