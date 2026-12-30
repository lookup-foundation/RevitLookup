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
using Avalonia.Styling;
using ProMarkdown.Controls;
using ProMarkdown.Services;

namespace RevitLookup.Desktop.Tests;

/// <summary>
///     Contains the builder of the emulator on the headless platform.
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
        // Skia draws in this format, and any other one adds a conversion of each pixel to each frame
        var options = new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false, FrameBufferFormat = PixelFormat.Bgra8888 };

        return AppBuilder.Configure<App>()
            .UseSkia()
            .WithInterFont()
            .UseHeadless(options)

            .AfterSetup(static _ => UnlimitedDoubleClick.Use())

            // The changelog contains pictures from the network, and no test depends on it
            .AfterSetup(static builder => builder.Instance!.Styles.Add(new Style(static selector => selector.OfType<MarkdownTextBlock>())
            {
                Setters = { new Setter(MarkdownTextBlock.ImageOptionsProperty, MarkdownImageOptions.BlockRemote) }
            }));
    }
}
