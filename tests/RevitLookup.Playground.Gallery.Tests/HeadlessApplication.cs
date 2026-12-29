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
using Avalonia.Headless;
using Avalonia.Platform;

namespace RevitLookup.Playground.Gallery.Tests;

/// <summary>
///     Contains the entry point of the gallery without a display.
/// </summary>
internal static class HeadlessApplication
{
    /// <summary>
    ///     Creates the builder of the application.
    /// </summary>
    /// <returns>The <see cref="AppBuilder" />.</returns>
    [UsedImplicitly(Reason = "The headless session calls the method")]
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UseSkia()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false, FrameBufferFormat = PixelFormat.Bgra8888 });
    }
}
