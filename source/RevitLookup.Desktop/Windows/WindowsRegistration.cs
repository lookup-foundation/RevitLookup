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

using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Navigation;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Windows.Placement;

namespace RevitLookup.Desktop.Windows;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the windows.
/// </summary>
internal static class WindowsRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the window, its document, its view model, and the service that opens it to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddWindows()
        {
            services.AddSettingsFile("Window.json", SettingsJsonContext.Default.WindowPlacement);
            services.AddSingleton<WindowPlacementService>();
            services.AddRevitMainWindow();

            services.AddSingleton<WindowService>();
            services.AddSingleton<IWindowService>(static provider => provider.GetRequiredService<WindowService>());
            services.AddHostedService(static provider => provider.GetRequiredService<WindowService>());

            services.AddScoped<INavigationPageFactory, NavigationPageFactory>();
            services.AddScoped<IContentDialogService, ContentDialogService>();
            services.AddScoped<IDeletionDialog, DeletionDialog>();
            services.AddScoped<WindowDocument>();
            services.AddScoped<LookupWindowViewModel>();
            services.AddScoped<LookupWindow>();

            return services;
        }

        private void AddRevitMainWindow()
        {
            if (OperatingSystem.IsWindowsVersionAtLeast(major: 6, minor: 0, build: 6000))
            {
                services.AddSingleton<IRevitMainWindow, RevitMainWindow>();
            }
            else
            {
                services.AddSingleton<IRevitMainWindow, MissingRevitMainWindow>();
            }
        }
    }
}
