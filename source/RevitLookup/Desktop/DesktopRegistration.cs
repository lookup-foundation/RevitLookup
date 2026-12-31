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
using Microsoft.Extensions.Logging;
using RevitLookup.Backend.Connections;
using RevitLookup.Backend.Desktop;
using RevitLookup.Contracts.Desktop;

namespace RevitLookup.Desktop;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the window process.
/// </summary>
internal static class DesktopRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the window process to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="addinDirectory">The folder of the add-in, which contains the program of the window.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddWindowProcess(string addinDirectory)
        {
            services.AddSingleton<IWindowProcess, WindowProcess>();
            services.AddSingleton(provider =>
            {
                var executablePath = Path.Combine(addinDirectory, "Desktop", "RevitLookup.Desktop.exe");
                var launcher = new DesktopLauncher(executablePath, provider.GetRequiredService<AddinContractsFactory<Document>>().CreateWindowContracts, provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<DesktopLauncher>>());
                launcher.Failed += DesktopFailureDialog.OnDesktopLauncherFailed;

                return launcher;
            });

            return services;
        }
    }
}
