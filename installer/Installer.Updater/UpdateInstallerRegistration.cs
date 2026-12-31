using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RevitLookup.ServiceDefaults;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Signatures;

namespace Installer.Updater;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the installation of an update.
/// </summary>
internal static class UpdateInstallerRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the <see cref="UpdateInstaller" /> to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="commandLine">The arguments of the background process.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddUpdateInstaller(UpdaterCommandLine commandLine)
        {
            services.AddSingleton(commandLine);
            services.AddSingleton(new RevitProcesses(commandLine.RevitVersion, static () => []));
            services.AddSingleton(provider => new UpdateStore(Path.GetDirectoryName(commandLine.PackagePath)!, provider.GetRequiredService<ILogger<UpdateStore>>()));
            services.AddSingleton<ISignatureVerifier>(static provider => new AuthenticodeSignature(Environment.ProcessPath!, BuildEnvironment.IsProduction, provider.GetRequiredService<ILogger<AuthenticodeSignature>>()));
            services.AddSingleton<IWindowsInstaller, WindowsInstaller>();
            services.AddSingleton<UpdateInstaller>();

            return services;
        }
    }
}
