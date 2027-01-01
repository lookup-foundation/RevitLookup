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
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sections.Application;
using RevitLookup.Desktop.Sections.Model;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the sections with a tree.
/// </summary>
internal static class ExplorerRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the sections Model and Application with their trees to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>The key of a tree and of its parts is the section. Each window has its own trees.</remarks>
        public IServiceCollection AddExplorer()
        {
            services.AddTree(Section.Model);
            services.AddTree(Section.Application);
            services.AddSection<ModelView, ModelViewModel>();
            services.AddSection<ApplicationView, ApplicationViewModel>();

            return services;
        }

        private void AddTree(Section section)
        {
            services.AddKeyedScoped<RevitRequests>(section);
            services.AddKeyedScoped<RequestRunner>(section);
            services.AddKeyedScoped<ObjectReader>(section);
            services.AddKeyedScoped<ObjectCommands>(section);
            services.AddKeyedScoped<ExplorerViewModel>(section);
        }
    }
}
