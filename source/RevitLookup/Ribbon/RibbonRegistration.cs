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

using System.IO;
using Autodesk.Revit.ApplicationServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Ribbon;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the ribbon.
/// </summary>
internal static class RibbonRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the buttons on the ribbon and their settings to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddRibbon()
        {
            services.AddSingleton(static provider =>
            {
                var productFolder = ProductFolderOptions.FromEnvironment(provider.GetRequiredService<IHostEnvironment>().EnvironmentName);
                var revitVersion = provider.GetRequiredService<ControlledApplication>().VersionNumber;
                var settingsPath = Path.Combine(productFolder.RoamingDataPath, revitVersion, "Settings", "General.json");

                return new RibbonSettings(settingsPath, provider.GetRequiredService<ILogger<RibbonSettings>>());
            });

            return services.AddHostedService<RibbonService>();
        }
    }
}
