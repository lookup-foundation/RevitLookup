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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.BottomPanel.Profiler;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.BottomPanel;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the panel at the bottom of a window.
/// </summary>
internal static class BottomPanelRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the panel at the bottom and the views of its tabs to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>The sections of a window have the same panel. The size of the panel is the same in all windows.</remarks>
        public IServiceCollection AddBottomPanel()
        {
            services.AddSettingsFile("BottomPanel.json", SettingsJsonContext.Default.BottomPanelSettings);
            services.AddScoped<BottomPanelViewModel>();
            services.AddScoped<BottomPanelView>();
            services.AddTransient<EventsView>();
            services.AddTransient<ProfilerView>();

            return services;
        }
    }
}
