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

using Avalonia.Markup.Xaml;
using LookupFoundation.UI.Avalonia.Playground;
using LookupFoundation.UI.Avalonia.Playground.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RevitLookup.Desktop.Sections.About.Software;
using RevitLookup.Playground.Gallery.Emulators;
using RevitLookup.Playground.Gallery.ViewModels;
using RevitLookup.Playground.Gallery.Views;

namespace RevitLookup.Playground.Gallery;

/// <summary>
///     Represents the gallery of the controls and the windows of RevitLookup.
/// </summary>
internal sealed class App : PlaygroundApplication
{
    /// <inheritdoc />
    public override void Initialize()
    {
        base.Initialize();
        AvaloniaXamlLoader.Load(this);
    }

    /// <inheritdoc />
    protected override void ConfigureHost(HostApplicationBuilder builder)
    {
        builder.Services.AddScoped<PlaygroundViewModel, GalleryViewModel>();
        builder.Services.AddEmulators();
        builder.Services.AddSoftwareList();
        builder.Services.AddGalleryViews();
        builder.Services.AddGalleryViewModels();
    }
}
