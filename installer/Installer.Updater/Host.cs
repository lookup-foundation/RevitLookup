using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.ServiceDefaults.Logging;

namespace Installer.Updater;

/// <summary>
///     Contains the composition root of the updater.
/// </summary>
internal static class Host
{
    /// <summary>
    ///     Installs the update.
    /// </summary>
    /// <param name="commandLine">The arguments of the background process.</param>
    /// <returns>The exit code of the updater.</returns>
    public static int Run(UpdaterCommandLine commandLine)
    {
        using var host = CreateBuilder(commandLine, BuildEnvironment.Name).Build();

        return Run(host);
    }

    /// <summary>
    ///     Installs the update with the services of a host.
    /// </summary>
    /// <param name="host">The host with the services of the updater.</param>
    /// <returns>The exit code of the updater.</returns>
    public static int Run(IHost host)
    {
        host.Start();
        var exitCode = host.Services.GetRequiredService<UpdateInstaller>().Run();

        host.StopAsync()
            .GetAwaiter()
            .GetResult();

        return exitCode;
    }

    /// <summary>
    ///     Creates the builder with the services of the updater.
    /// </summary>
    /// <param name="commandLine">The arguments of the background process.</param>
    /// <param name="environmentName">The name of the environment. The configuration of <c>Production</c> contains no environment variables.</param>
    /// <returns>The <see cref="HostApplicationBuilder" />.</returns>
    public static HostApplicationBuilder CreateBuilder(UpdaterCommandLine commandLine, string environmentName)
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = "Installer.Updater",
            EnvironmentName = environmentName,
            DisableDefaults = true
        });

        if (!builder.Environment.IsProduction())
        {
            builder.Configuration.AddEnvironmentVariables();
        }

        builder.Services.AddProductFolder(builder.Configuration, environmentName);
        builder.AddFileLogging("Updater");
        builder.Services.AddUpdateInstaller(commandLine);

        return builder;
    }
}
