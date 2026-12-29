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

namespace RevitLookup.Playground.Gallery;

/// <summary>
///     Contains the entry point of the gallery.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Shows the gallery until a person closes its window.
    /// </summary>
    /// <param name="args">The arguments of the command line.</param>
    [STAThread]
    public static void Main(string[] args)
    {
        // The main window of RevitLookup hides instead of closing, and it would block the exit
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnMainWindowClose);
    }

    /// <summary>
    ///     Creates the builder of the application.
    /// </summary>
    /// <returns>The <see cref="AppBuilder" />.</returns>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
    }
}
