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
using Microsoft.Extensions.DependencyInjection.Extensions;
using RevitLookup.Contracts.Background;
using RevitLookup.Updates;

namespace RevitLookup.Cli.Background;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the server of the background process.
/// </summary>
internal static class BackgroundRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the registry of the open Revit processes, the server of the pipe, and the end of the idle process to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="revitVersion">The year in the name of the Revit version.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddBackgroundServer(string revitVersion)
        {
            services.TryAddSingleton(TimeProvider.System);
            services.Configure<BackgroundOptions>(options => options.RevitVersion = revitVersion);

            services.AddSingleton<SessionRegistry>();
            services.AddSingleton<Func<IClientConnector, ISessionRegistry>>(static provider =>
            {
                var registry = provider.GetRequiredService<SessionRegistry>();
                var updates = provider.GetService<UpdateService>();

                return connector => new BackgroundConnection(registry, updates, connector);
            });

            services.AddSingleton<BackgroundServer>();
            services.AddHostedService(static provider => provider.GetRequiredService<BackgroundServer>());
            services.AddHostedService<IdleExitService>();

            return services;
        }
    }
}
