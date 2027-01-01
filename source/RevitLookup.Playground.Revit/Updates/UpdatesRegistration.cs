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
using RevitLookup.Updates.Releases;

namespace RevitLookup.Playground.Revit.Updates;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the connection to the emulated GitHub.
/// </summary>
internal static class UpdatesRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the releases and the settings of the emulated GitHub to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="address">The address of the server.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddEmulatedGitHub(Uri address)
        {
            services.Configure<GitHubOptions>(options => options.Address = address);
            services.AddGitHubReleases();
            services.AddHttpClient<GitHubSettingsClient>(client => client.BaseAddress = address).RemoveAllLoggers();

            return services;
        }
    }
}
