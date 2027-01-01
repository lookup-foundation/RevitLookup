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
using RevitLookup.Desktop.BottomPanel.Events.Arguments;
using RevitLookup.Desktop.BottomPanel.Events.Filters;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.BottomPanel.Events;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the events of Revit.
/// </summary>
internal static class EventsRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the recorder, the filter, and the list of the events to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>All windows show the same events. Each window has a separate search and a separate selection.</remarks>
        public IServiceCollection AddEvents()
        {
            services.AddSettingsFile("Events.json", SettingsJsonContext.Default.EventSettings);
            services.AddSingleton<EventRecorder>();
            services.AddHostedService(static provider => provider.GetRequiredService<EventRecorder>());

            services.AddScoped<EventArgumentsReader>();
            services.AddScoped<EventReader>();
            services.AddScoped<EventFilterViewModel>();
            services.AddScoped<EventArgumentsViewModel>();
            services.AddScoped<EventsViewModel>();

            return services;
        }
    }
}
