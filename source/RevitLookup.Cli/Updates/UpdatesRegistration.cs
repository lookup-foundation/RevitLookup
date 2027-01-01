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

using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RevitLookup.Cli.Background;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Updates;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Releases;
using RevitLookup.Updates.Signatures;

namespace RevitLookup.Cli.Updates;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the update of RevitLookup.
/// </summary>
internal static class UpdatesRegistration
{
    private const string FolderName = "Updates";
    private const string UpdaterFolderName = "Updater";

    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the service that finds, downloads, and installs an update to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="configuration">The configuration with the section <see cref="GitHubOptions.ConfigurationSectionName" />.</param>
        /// <param name="product">The installation that contains this program.</param>
        /// <param name="revitVersion">The year in the name of the Revit version.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddUpdates(IConfiguration configuration, InstalledProduct product, string revitVersion)
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddOptions<GitHubOptions>().Bind(configuration.GetSection(GitHubOptions.ConfigurationSectionName));

            services.AddSingleton(product);
            services.AddSingleton(provider => new UpdateStore(Path.Combine(provider.GetRequiredService<IOptions<ProductFolderOptions>>().Value.LocalDataPath, revitVersion, FolderName), provider.GetRequiredService<ILogger<UpdateStore>>()));
            services.AddSingleton<IReleaseSource>(static provider => GitHubReleases.Create(provider.GetRequiredService<IOptions<GitHubOptions>>().Value.Address));
            services.AddSingleton<ISignatureVerifier>(static provider => new AuthenticodeSignature(Environment.ProcessPath!, BuildEnvironment.IsProduction, provider.GetRequiredService<ILogger<AuthenticodeSignature>>()));
            services.AddSingleton<IRevitProcesses>(provider =>
            {
                var registry = provider.GetRequiredService<SessionRegistry>();

                return new RevitProcesses(revitVersion, () => registry.GetSessions().Select(static session => session.ProcessId));
            });

            services.AddSingleton<IUpdater>(provider =>
            {
                var installedFolder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", UpdaterFolderName));
                var copyFolder = Path.Combine(provider.GetRequiredService<UpdateStore>().Folder, UpdaterFolderName);

                return new UpdaterLauncher(revitVersion, installedFolder, copyFolder, Process.Start);
            });

            services.AddSingleton<UpdateService>();
            services.AddHostedService<UpdateLifetimeService>();

            return services;
        }
    }
}
