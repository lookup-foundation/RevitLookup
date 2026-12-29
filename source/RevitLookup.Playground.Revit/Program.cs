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
using Microsoft.Extensions.Configuration;
using RevitLookup.Contracts.Folders;

namespace RevitLookup.Playground.Revit;

/// <summary>
///     Contains the entry point of the emulator.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Starts the emulated Revit with its control panel.
    /// </summary>
    /// <param name="args">The arguments of the command line.</param>
    [STAThread]
    public static void Main(string[] args)
    {
        var builder = EmulatorHost.CreateBuilder(args);

        // The background process has the same product folder as the emulator
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, builder.Configuration[ConfigurationPath.Combine(ProductFolderOptions.ConfigurationSectionName, nameof(ProductFolderOptions.Name))]);

        EmulatorHost.Start(builder);
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        EmulatorHost.Stop();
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
            .LogToTrace();
    }
}
