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

namespace RevitLookup.Playground.Gallery.Tests;

/// <summary>
///     Represents the open window of the gallery.
/// </summary>
internal sealed class GalleryWindow : IDisposable
{
    private readonly IServiceScope _scope = PlaygroundHost.GetService<IServiceScopeFactory>().CreateScope();

    private GalleryWindow()
    {
        Window = _scope.ServiceProvider.GetRequiredService<PlaygroundWindow>();
    }

    /// <summary>
    ///     Gets the window.
    /// </summary>
    public PlaygroundWindow Window { get; }

    /// <summary>
    ///     Gets the services of the window.
    /// </summary>
    public IServiceProvider Services => _scope.ServiceProvider;

    /// <summary>
    ///     Gets the menu.
    /// </summary>
    public PlaygroundViewModel Menu => (PlaygroundViewModel)Window.DataContext!;

    /// <summary>
    ///     Opens the window.
    /// </summary>
    /// <param name="theme">The theme of the application.</param>
    /// <returns>The window with the home page.</returns>
    public static GalleryWindow Open(ThemeVariant? theme = null)
    {
        Application.Current!.RequestedThemeVariant = theme ?? ThemeVariant.Light;

        var gallery = new GalleryWindow();
        gallery.Window.Show();
        Settle();

        return gallery;
    }

    /// <summary>
    ///     Opens a page.
    /// </summary>
    /// <typeparam name="TPage">The type of the page.</typeparam>
    /// <returns>A task whose result contains the page.</returns>
    public async Task<TPage> OpenAsync<TPage>() where TPage : Control
    {
        return (TPage)await OpenAsync(Menu.MenuItems.SelectMany(static item => item.Children).Single(static item => item.PageType == typeof(TPage)));
    }

    /// <summary>
    ///     Opens a page and waits for the values that it reads from the emulated Revit.
    /// </summary>
    /// <param name="item">The item of the page in the menu.</param>
    /// <returns>A task whose result contains the page.</returns>
    public async Task<Control> OpenAsync(NavigationItem item)
    {
        await _scope.ServiceProvider.GetRequiredService<INavigationService>().SetRootAsync(item.PageType!, item.Header as string);
        Settle();

        var page = Window.GetVisualDescendants().OfType<Control>().Last(control => control.GetType() == item.PageType);

        if (page.DataContext?.GetType().GetProperty("LoadCommand")?.GetValue(page.DataContext) is IAsyncRelayCommand { ExecutionTask: { } loading })
        {
            await loading;
            Settle();
        }

        return page;
    }

    /// <summary>
    ///     Runs the pending jobs and draws the frames of the animations.
    /// </summary>
    public static void Settle()
    {
        for (var tick = 0; tick < 15; tick++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    /// <summary>
    ///     Waits for a condition.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the waiting.</returns>
    public static async Task WaitAsync(Func<bool> condition, CancellationToken cancellationToken)
    {
        while (!condition())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }

        Settle();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Window.Close();
        _scope.Dispose();
        PlaygroundHost.Stop();
    }
}
