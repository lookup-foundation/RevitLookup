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
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RevitLookup.Desktop.Objects;
using RevitLookup.Ipc.Connections;
using RevitLookup.Ipc.Pipes;

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the connection to Revit.
/// </summary>
internal static class SessionsRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the session, the connection that fills it, and the contracts of the add-in to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="pipeName">The name of the pipe of the add-in.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>The contracts resolve after the connection.</remarks>
        public IServiceCollection AddSession(string pipeName)
        {
            services.AddOptions<AddinConnectionOptions>().Configure(options => options.PipeName = pipeName);
            services.AddSingleton<IValidateOptions<AddinConnectionOptions>, AddinConnectionOptionsValidator>();
            services.AddSingleton<Func<CancellationToken, Task<Stream>>>(static provider =>
            {
                var options = provider.GetRequiredService<IOptions<AddinConnectionOptions>>().Value;

                return async cancellationToken => await PipeClient.ConnectAsync(options.PipeName, options.ConnectTimeout, cancellationToken);
            });

            services.AddSingleton<RevitSession>();
            services.AddSingleton<AddinConnection>();
            services.AddSingleton<IHostLifetime>(static provider => provider.GetRequiredService<AddinConnection>());

            services.AddContract(client => client.Session);
            services.AddContract(client => client.Tree);
            services.AddContract(client => client.Inspection);
            services.AddContract(client => client.Editing);
            services.AddContract(client => client.Selection);
            services.AddContract(client => client.Events);
            services.AddContract(client => client.Geometry);
            services.AddContract(client => client.Modules);
            services.AddContract(client => client.Identifiers);
            services.AddContract(client => client.Search);
            services.AddContract(client => client.Updates);

            services.AddTransient<RevitRequests>();
            services.AddTransient<RequestRunner>();
            services.AddSingleton<RevitWaitTimer>();
            services.AddSingleton<OpenObjects>();
            services.AddSingleton<ObjectDescriptions>();

            return services;
        }

        private void AddContract<TContract>(Func<AddinClient, TContract> select) where TContract : class
        {
            services.AddSingleton(provider => select(provider.GetRequiredService<AddinConnection>().Client));
        }
    }
}
