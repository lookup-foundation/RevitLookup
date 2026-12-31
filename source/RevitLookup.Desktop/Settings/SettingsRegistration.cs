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
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings.CommandLine;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Settings.Geometry;
using RevitLookup.Desktop.Settings.Mcp;
using RevitLookup.Desktop.Settings.Mcp.Clients;
using RevitLookup.Desktop.Settings.Shortcuts;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Desktop.Settings;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the settings.
/// </summary>
internal static class SettingsRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the settings files and the section Settings with its pages to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>
        ///     The section shows the pages in the order of their registration.
        ///     The host starts the transfer of the settings after the connection of <see cref="SessionsRegistration" />, which reports the version of Revit.
        /// </remarks>
        public IServiceCollection AddSettings()
        {
            services.AddHostedService<SettingsTransfer>();

            services.AddSettingsFile(GeneralSettings.FileName, SettingsJsonContext.Default.GeneralSettings);
            services.AddScoped<SettingsPageViewModel, GeneralPageViewModel>();
            services.AddScoped<SettingsPageViewModel, GeometryPageViewModel>();

            services.AddSingleton(AiClientFolders.CurrentUser);
            services.AddSingleton<AiClientSettings>();
            services.AddSingleton<McpServerSettingsFile>();
            services.AddScoped<SettingsPageViewModel, McpPageViewModel>();

            services.AddSingleton(static provider => LauncherFolders.Create(provider.GetRequiredService<IOptions<ProductFolderOptions>>().Value));
            services.AddSingleton(TerminalFolders.CurrentUser);
            services.AddSingleton<TerminalProgram>();
            services.AddSingleton(static provider => new Terminal(provider.GetRequiredService<TerminalFolders>(), static program => Process.Start(program)?.Dispose(), provider.GetRequiredService<ILogger<Terminal>>()));
            services.AddScoped<SettingsPageViewModel, CommandLinePageViewModel>();

            services.AddScoped<SettingsPageViewModel, ShortcutsPageViewModel>();

            services.AddSection<SettingsView, SettingsViewModel>();

            return services;
        }

        /// <summary>
        ///     Adds a file with settings to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <typeparam name="TSettings">The type of the settings.</typeparam>
        /// <param name="fileName">The name of the file.</param>
        /// <param name="typeInfo">The JSON contract of the settings.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddSettingsFile<TSettings>(string fileName, JsonTypeInfo<TSettings> typeInfo) where TSettings : class, new()
        {
            return services.AddSingleton(provider => ActivatorUtilities.CreateInstance<SettingsFile<TSettings>>(provider, fileName, typeInfo));
        }
    }
}
