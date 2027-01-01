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

using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace RevitLookup.Updates.Releases;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the releases of RevitLookup on GitHub.
/// </summary>
public static class GitHubReleasesRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the client of the releases on GitHub to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>An <see cref="IHttpClientBuilder" /> that can be used to further customize the client.</returns>
        /// <remarks>
        ///     <see cref="GitHubOptions" /> contains the address of the server.
        ///     The client uses the proxy of Windows and never repeats a request.
        /// </remarks>
        public IHttpClientBuilder AddGitHubReleases()
        {
            // The update service uses the same client until the process ends. If the handler of this client expires, a timer of the factory checks it every ten seconds.
            return services.AddHttpClient<IReleaseSource, GitHubReleases>(ConfigureAddress)
                .ConfigurePrimaryHttpMessageHandler(CreateHandler)
                .SetHandlerLifetime(Timeout.InfiniteTimeSpan)
                .RemoveAllLoggers();
        }
    }

    private static void ConfigureAddress(IServiceProvider provider, HttpClient client)
    {
        client.BaseAddress = provider.GetRequiredService<IOptions<GitHubOptions>>().Value.Address;
    }

    private static SocketsHttpHandler CreateHandler()
    {
        return new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            DefaultProxyCredentials = CredentialCache.DefaultCredentials
        };
    }
}
