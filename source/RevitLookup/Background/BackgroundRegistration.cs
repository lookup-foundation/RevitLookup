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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Backend.Connections;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates;
using RevitLookup.Ipc.Background;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Background;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the background process.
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
        ///     Adds the background process with the connections of the command line and with the update to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddBackgroundProcess()
        {
            services.AddSingleton(static provider =>
            {
                var environment = provider.GetRequiredService<IHostEnvironment>();
                var executablePath = Path.Combine(environment.ContentRootPath, "Cli", "RevitLookup.Cli.exe");
                var productFolder = ProductFolderOptions.FromEnvironment(environment.EnvironmentName);

                return new SessionRegistryConnection(executablePath, productFolder.Name, provider.GetRequiredService<ISession>(), provider.GetRequiredService<AddinContractsFactory<Document>>().CreateCommandContracts, provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<SessionRegistryConnection>>());
            });

            services.AddSingleton<IUpdates>(static provider => provider.GetRequiredService<SessionRegistryConnection>().Updates);

            return services.AddHostedService<SessionRegistrationService>();
        }
    }
}
