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
using Microsoft.Extensions.Logging;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Playground.Revit.Background;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to connect the command line.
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
        ///     Adds the registration of the emulated Revit for the command line to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddSessionRegistration()
        {
            var fileName = OperatingSystem.IsWindows() ? "RevitLookup.Cli.exe" : "RevitLookup.Cli";
            var executablePath = Path.Combine(AppContext.BaseDirectory, "Cli", fileName);

            return services.AddSingleton<IHostedService>(provider => new SessionRegistrationService(executablePath, ProductFolderOptions.FromEnvironment(BuildEnvironment.Name).Name, provider.GetRequiredService<DesktopSession>(), TimeProvider.System, provider.GetRequiredService<ILogger<SessionRegistrationService>>()));
        }
    }
}
