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
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Navigation;
using LookupFoundation.UI.Avalonia.Playground;
using LookupFoundation.UI.Avalonia.Playground.ViewModels;
using LookupFoundation.UI.Avalonia.Playground.Views;
using Microsoft.Extensions.DependencyInjection;

namespace RevitLookup.Playground.Tests.Gallery;

internal sealed class GalleryWindow : IDisposable
{
    private readonly IServiceScope _scope = PlaygroundHost.GetService<IServiceScopeFactory>().CreateScope();

    private GalleryWindow()
    {
        Window = _scope.ServiceProvider.GetRequiredService<PlaygroundWindow>();
    }

    public PlaygroundWindow Window { get; }

    public PlaygroundViewModel Menu => (PlaygroundViewModel)Window.DataContext!;

    public IServiceProvider Services => _scope.ServiceProvider;

    public static GalleryWindow Open(ThemeVariant theme)
    {
        Application.Current!.RequestedThemeVariant = theme;

        var gallery = new GalleryWindow();
        gallery.Window.Show();
        RunJobs();

        return gallery;
    }

    public async Task<Control> OpenAsync(NavigationItem item)
    {
        await _scope.ServiceProvider.GetRequiredService<INavigationService>().SetRootAsync(item.PageType!, item.Header);
        RunJobs();

        var page = Window.GetVisualDescendants().OfType<Control>().Last(control => control.GetType() == item.PageType);

        if (page.DataContext?.GetType().GetProperty("LoadCommand")?.GetValue(page.DataContext) is IAsyncRelayCommand { ExecutionTask: { } loading })
        {
            await loading;
            RunJobs();
        }

        return page;
    }

    public void Dispose()
    {
        Window.Close();
        _scope.Dispose();
        PlaygroundHost.Stop();
    }

    private static void RunJobs()
    {
        for (var tick = 0; tick < 15; tick++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }
}
