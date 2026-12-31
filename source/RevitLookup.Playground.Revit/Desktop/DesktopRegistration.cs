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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Playground.Revit.Desktop;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the emulated add-in.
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
        ///     Adds the emulated add-in and its window process to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddDesktopSession()
        {
            var fileName = OperatingSystem.IsWindows() ? "RevitLookup.Desktop.exe" : "RevitLookup.Desktop";
            var executablePath = Path.Combine(AppContext.BaseDirectory, "Desktop", fileName);

            return services.AddSingleton(provider =>
            {
                var productFolder = provider.GetRequiredService<IOptions<ProductFolderOptions>>().Value;

                return new DesktopSession(executablePath, productFolder.Name, new WindowSettings(productFolder.RoamingDataPath), provider.GetRequiredService<IReleaseSource>(), TimeProvider.System, provider.GetRequiredService<ILoggerFactory>());
            });
        }
    }
}
