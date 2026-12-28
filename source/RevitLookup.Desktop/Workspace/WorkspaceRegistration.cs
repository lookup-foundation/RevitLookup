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
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Workspace;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the common parts of the sections Model and Revit.
/// </summary>
internal static class WorkspaceRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the panel at the bottom to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>Both sections of a window have the same panel. The size of the panel is the same in all windows.</remarks>
        public IServiceCollection AddWorkspace()
        {
            services.AddSettingsFile("BottomPanel.json", SettingsJsonContext.Default.BottomPanelSettings);
            services.AddScoped<BottomPanelViewModel>();

            return services;
        }
    }
}
