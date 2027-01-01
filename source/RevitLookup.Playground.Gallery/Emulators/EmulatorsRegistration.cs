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
using Microsoft.Extensions.Logging;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;

namespace RevitLookup.Playground.Gallery.Emulators;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the emulated Revit.
/// </summary>
internal static class EmulatorsRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the emulated Revit to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>The first page that requests a value of the model starts it. The pages of the controls show the values without the time of the slow members.</remarks>
        public IServiceCollection AddEmulators()
        {
            services.AddSingleton(static provider => new PageDesktop(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, provider.GetRequiredService<ILoggerFactory>()));
            services.AddTransient<PageInspector>();
            services.AddHttpClient();
            services.AddSingleton<PageRevit>();
            services.AddHostedService(static provider => provider.GetRequiredService<PageRevit>());
            services.AddScoped<PageWindow>();

            return services;
        }
    }
}
