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
using RevitLookup.Playground.Revit.ControlPanel.Documents;
using RevitLookup.Playground.Revit.ControlPanel.Product;
using RevitLookup.Playground.Revit.ControlPanel.Revit;
using RevitLookup.Playground.Revit.ControlPanel.Updates;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the control panel.
/// </summary>
internal static class ControlPanelRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the window of the control panel and its view models to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddControlPanel()
        {
            services.AddSingleton<RevitLookupViewModel>();
            services.AddSingleton<DocumentsViewModel>();
            services.AddSingleton<RandomEventsViewModel>();
            services.AddSingleton<RevitViewModel>();
            services.AddSingleton<UpdatesViewModel>();
            services.AddSingleton<PickViewModel>();
            services.AddSingleton<ControlPanelViewModel>();
            services.AddSingleton<ControlPanelWindow>();

            return services;
        }
    }
}
